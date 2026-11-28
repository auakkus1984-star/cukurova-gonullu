using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record HaneIstegi(string DosyaNo, string BasvuranAdSoyad, string? Telefon, string Adres, string? Mahalle,
    string? Ilce, int KisiSayisi, string? Notlar, double? Enlem, double? Boylam, bool Aktif = true);

public record UrunIstegi(string Ad, string Birim, string? Barkod, decimal KritikSeviye, DateOnly? SonKullanmaTarihi, bool Aktif = true);
public record StokHareketIstegi(StokHareketTipi Tip, decimal Miktar, string? Aciklama, Guid? BagisciId = null);

public static class HaneDepoEndpoints
{
    public static void Map(WebApplication app)
    {
        // ---------- İhtiyaç sahibi haneler ----------
        var h = app.MapGroup("/api/haneler").WithTags("İhtiyaç sahipleri").RequireAuthorization("GorevYonetim");

        h.MapGet("/", async (string? ara, AppDbContext db) =>
        {
            var q = db.Haneler.Where(x => x.Aktif);
            if (!string.IsNullOrWhiteSpace(ara))
            {
                var a = $"%{ara.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.DosyaNo, a) || EF.Functions.ILike(x.BasvuranAdSoyad, a)
                                 || EF.Functions.ILike(x.Adres, a) || (x.Mahalle != null && EF.Functions.ILike(x.Mahalle, a)));
            }
            return await q.OrderBy(x => x.DosyaNo).Take(200).ToListAsync();
        });

        h.MapGet("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var hane = await db.Haneler.FindAsync(id);
            if (hane is null) return Results.NotFound();
            var gecmis = await db.Gorevler.Where(g => g.HaneId == id)
                .OrderByDescending(g => g.OlusturmaTarihi).Take(50)
                .Select(g => new
                {
                    g.Id, g.Sira, g.Durum, g.OlusturmaTarihi, g.TamamlanmaTarihi,
                    Kalemler = g.Kalemler.Select(k => new { k.Urun!.Ad, k.Miktar, k.Urun.Birim })
                }).ToListAsync();
            log.Ekle("Goruntuledi", "Hane", id);
            await db.SaveChangesAsync();
            return Results.Ok(new { hane, gecmis });
        });

        // Mükerrer yardım kontrolü: son N günde bu haneye giden / yoldaki teslimatlar
        h.MapGet("/{id:guid}/mukerrer", async (Guid id, int? gun, AppDbContext db) =>
            await MukerrerAsync(db, id, gun ?? 30));

        h.MapPost("/", async (HaneIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (await db.Haneler.AnyAsync(x => x.DosyaNo == i.DosyaNo.Trim()))
                return Results.Problem("Bu dosya numarası kullanılıyor.", statusCode: 409);
            var hane = new Hane();
            Uygula(hane, i);
            db.Haneler.Add(hane);
            log.Ekle("Olusturdu", "Hane", hane.Id, hane.DosyaNo);
            await db.SaveChangesAsync();
            return Results.Ok(hane);
        });

        h.MapPut("/{id:guid}", async (Guid id, HaneIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var hane = await db.Haneler.FindAsync(id);
            if (hane is null) return Results.NotFound();
            if (await db.Haneler.AnyAsync(x => x.Id != id && x.DosyaNo == i.DosyaNo.Trim()))
                return Results.Problem("Bu dosya numarası kullanılıyor.", statusCode: 409);
            Uygula(hane, i);
            log.Ekle("Guncelledi", "Hane", hane.Id);
            await db.SaveChangesAsync();
            return Results.Ok(hane);
        });

        // ---------- Depo ----------
        var d = app.MapGroup("/api/urunler").WithTags("Depo");

        d.MapGet("/", async (bool? kritik, AppDbContext db) =>
        {
            var q = db.Urunler.Where(x => x.Aktif);
            if (kritik == true) q = q.Where(x => x.StokMiktari <= x.KritikSeviye);
            return await q.OrderBy(x => x.Ad).ToListAsync();
        }).RequireAuthorization("Ofis");

        d.MapGet("/barkod/{barkod}", async (string barkod, AppDbContext db) =>
            await db.Urunler.FirstOrDefaultAsync(x => x.Barkod == barkod) is { } u ? Results.Ok(u) : Results.NotFound())
            .RequireAuthorization("Ofis");

        d.MapGet("/{id:guid}/hareketler", async (Guid id, AppDbContext db) =>
            await db.StokHareketleri.Where(x => x.UrunId == id).OrderByDescending(x => x.Tarih).Take(300)
                .Select(x => new { x.Id, x.Miktar, x.Tip, x.Aciklama, x.GorevId, x.Tarih, Bagisci = x.Bagisci != null ? x.Bagisci.Ad : null })
                .ToListAsync())
            .RequireAuthorization("Ofis");

        d.MapPost("/", async (UrunIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Barkod is not null && await db.Urunler.AnyAsync(x => x.Barkod == i.Barkod))
                return Results.Problem("Bu barkod başka bir üründe kayıtlı.", statusCode: 409);
            var u = new Urun { Ad = i.Ad.Trim(), Birim = i.Birim.Trim(), Barkod = i.Barkod, KritikSeviye = i.KritikSeviye, SonKullanmaTarihi = i.SonKullanmaTarihi, Aktif = i.Aktif };
            db.Urunler.Add(u);
            log.Ekle("Olusturdu", "Urun", u.Id, u.Ad);
            await db.SaveChangesAsync();
            return Results.Ok(u);
        }).RequireAuthorization("Depo");

        d.MapPut("/{id:guid}", async (Guid id, UrunIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var u = await db.Urunler.FindAsync(id);
            if (u is null) return Results.NotFound();
            if (i.Barkod is not null && await db.Urunler.AnyAsync(x => x.Id != id && x.Barkod == i.Barkod))
                return Results.Problem("Bu barkod başka bir üründe kayıtlı.", statusCode: 409);
            u.Ad = i.Ad.Trim(); u.Birim = i.Birim.Trim(); u.Barkod = i.Barkod; u.KritikSeviye = i.KritikSeviye;
            u.SonKullanmaTarihi = i.SonKullanmaTarihi; u.Aktif = i.Aktif;
            log.Ekle("Guncelledi", "Urun", u.Id);
            await db.SaveChangesAsync();
            return Results.Ok(u);
        }).RequireAuthorization("Depo");

        // Giriş / çıkış / sayım. Sayımda Miktar = sayılan gerçek miktar.
        d.MapPost("/{id:guid}/hareket", async (Guid id, StokHareketIstegi i, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
        {
            if (i.Miktar < 0 || (i.Tip != StokHareketTipi.Sayim && i.Miktar == 0))
                return Results.Problem("Miktar geçersiz.", statusCode: 400);

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($@"SELECT 1 FROM ""Urunler"" WHERE ""Id"" = {id} FOR UPDATE");
            var u = await db.Urunler.FirstOrDefaultAsync(x => x.Id == id);
            if (u is null) return Results.NotFound();

            var fark = i.Tip switch
            {
                StokHareketTipi.Giris => i.Miktar,
                StokHareketTipi.Cikis => -i.Miktar,
                _ => i.Miktar - u.StokMiktari,
            };
            u.StokMiktari += fark;
            if (i.BagisciId is not null && (i.Tip != StokHareketTipi.Giris || !await db.Bagiscilar.AnyAsync(x => x.Id == i.BagisciId)))
                return Results.Problem("Bağışçı yalnızca stok girişinde ve kayıtlı bir bağışçı için seçilebilir.", statusCode: 400);
            db.StokHareketleri.Add(new StokHareketi { UrunId = id, Miktar = fark, Tip = i.Tip, Aciklama = i.Aciklama, BagisciId = i.BagisciId, KullaniciId = ctx.User.Id() });
            log.Ekle(i.Tip.ToString(), "Urun", id, $"{fark:+0.##;-0.##;0} {u.Birim}");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(u);
        }).RequireAuthorization("Depo");
    }

    public static async Task<object> MukerrerAsync(AppDbContext db, Guid haneId, int gun)
    {
        var sinir = DateTime.UtcNow.AddDays(-Math.Clamp(gun, 1, 365));
        return await db.Gorevler
            .Where(g => g.HaneId == haneId && g.Durum != GorevDurumu.Iptal
                        && (g.Durum != GorevDurumu.Tamamlandi || g.TamamlanmaTarihi >= sinir))
            .OrderByDescending(g => g.OlusturmaTarihi)
            .Select(g => new
            {
                g.Id, g.Sira, g.Durum, g.OlusturmaTarihi, g.TamamlanmaTarihi,
                Kalemler = g.Kalemler.Select(k => k.Urun!.Ad + " ×" + k.Miktar.ToString())
            }).ToListAsync();
    }

    private static void Uygula(Hane h, HaneIstegi i)
    {
        h.DosyaNo = i.DosyaNo.Trim(); h.BasvuranAdSoyad = i.BasvuranAdSoyad.Trim(); h.Telefon = i.Telefon;
        h.Adres = i.Adres.Trim(); h.Mahalle = i.Mahalle; h.Ilce = i.Ilce; h.KisiSayisi = Math.Max(1, i.KisiSayisi);
        h.Notlar = i.Notlar; h.Enlem = i.Enlem; h.Boylam = i.Boylam; h.Aktif = i.Aktif;
    }
}
