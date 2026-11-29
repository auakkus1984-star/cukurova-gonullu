using System.Globalization;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record EvrakIstegi(
    EvrakYonu Yon, DateOnly? BelgeTarihi, string? BelgeSayisi, string Kurum, string Konu, string? Ozet,
    string? DosyaKodu, string? TeslimSekli, Ivedilik Ivedilik, bool Gizli, bool CevapGerekli, DateOnly? SonCevapTarihi,
    Guid? IlgiliEvrakId, Guid? ResmiYaziId);
public record HavaleIstegi(Guid KullaniciId, string? Not);
public record KapatIstegi(string? Not);

/// <summary>Gelen-giden evrak: kayıt numarası, havale, cevap takibi, ekler.</summary>
public static class EvrakEndpoints
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/evraklar").WithTags("Gelen-giden evrak").RequireAuthorization("GorevYonetim");

        // Liste: ?yon=Gelen&yil=2026&durum=Havalede&ara=valilik&bana=true&geciken=true
        g.MapGet("/", async (EvrakYonu? yon, int? yil, EvrakDurumu? durum, string? ara, bool? bana, bool? geciken, HttpContext h, AppDbContext db) =>
        {
            var q = db.Evraklar.AsQueryable();
            if (yon is not null) q = q.Where(x => x.Yon == yon);
            if (yil is not null) q = q.Where(x => x.Yil == yil);
            if (durum is not null) q = q.Where(x => x.Durum == durum);
            if (bana == true) { var ben = h.User.Id(); q = q.Where(x => x.HavaleEdilenId == ben && x.Durum == EvrakDurumu.Havalede); }
            if (geciken == true)
            {
                var bugun = Turkiye.Bugun();
                q = q.Where(x => x.CevapGerekli && x.SonCevapTarihi < bugun && (x.Durum == EvrakDurumu.Kayitli || x.Durum == EvrakDurumu.Havalede));
            }
            if (!string.IsNullOrWhiteSpace(ara))
            {
                var a = $"%{ara.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.Konu, a) || EF.Functions.ILike(x.Kurum, a)
                    || (x.BelgeSayisi != null && EF.Functions.ILike(x.BelgeSayisi, a)) || (x.Ozet != null && EF.Functions.ILike(x.Ozet, a)));
            }
            var liste = await q.Include(x => x.HavaleEdilen)
                .OrderByDescending(x => x.KayitTarihi).Take(500)
                .Select(x => new { e = x, EkSayisi = x.Ekler.Count }).ToListAsync();
            return liste.Select(x => Ozet(x.e, x.EkSayisi, h));
        });

        // Pano ve uyarı şeridi için sayılar
        g.MapGet("/ozet", async (HttpContext h, AppDbContext db) =>
        {
            var ben = h.User.Id();
            var bugun = Turkiye.Bugun();
            var uc = bugun.AddDays(3);
            var acik = db.Evraklar.Where(x => x.CevapGerekli && (x.Durum == EvrakDurumu.Kayitli || x.Durum == EvrakDurumu.Havalede));
            return new
            {
                BanaHavale = await db.Evraklar.CountAsync(x => x.HavaleEdilenId == ben && x.Durum == EvrakDurumu.Havalede),
                CevapBekleyen = await acik.CountAsync(),
                Geciken = await acik.CountAsync(x => x.SonCevapTarihi < bugun),
                SuresiYaklasan = await acik.CountAsync(x => x.SonCevapTarihi >= bugun && x.SonCevapTarihi <= uc),
                BuYilGelen = await db.Evraklar.CountAsync(x => x.Yil == bugun.Year && x.Yon == EvrakYonu.Gelen),
                BuYilGiden = await db.Evraklar.CountAsync(x => x.Yil == bugun.Year && x.Yon == EvrakYonu.Giden),
            };
        });

        g.MapGet("/{id:guid}", async (Guid id, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Evraklar.Include(e => e.HavaleEdilen).Include(e => e.Ekler).FirstOrDefaultAsync(e => e.Id == id);
            if (x is null) return Results.NotFound();
            if (!GorebilirMi(x, h)) return Results.Problem("Bu evrak gizli; yalnızca başkan, yönetici ve havale edilen kişi görebilir.", statusCode: 403);
            if (x.Gizli) { log.Ekle("Goruntuledi", "Evrak", x.Id, x.KayitNo); await db.SaveChangesAsync(); }
            var ilgili = x.IlgiliEvrakId is null ? null
                : await db.Evraklar.Where(e => e.Id == x.IlgiliEvrakId).Select(e => new { e.Id, e.Yon, e.Yil, e.Sira, e.Konu, e.Kurum }).FirstOrDefaultAsync();
            var cevaplar = await db.Evraklar.Where(e => e.IlgiliEvrakId == id)
                .OrderBy(e => e.KayitTarihi).Select(e => new { e.Id, e.Yon, e.Yil, e.Sira, e.Konu, e.Kurum, e.KayitTarihi }).ToListAsync();
            return Results.Ok(new
            {
                Evrak = Detay(x),
                Ilgili = ilgili is null ? null : new { ilgili.Id, KayitNo = No(ilgili.Yon, ilgili.Yil, ilgili.Sira), ilgili.Konu, ilgili.Kurum },
                Cevaplar = cevaplar.Select(c => new { c.Id, KayitNo = No(c.Yon, c.Yil, c.Sira), c.Konu, c.Kurum, c.KayitTarihi }),
            });
        });

        g.MapPost("/", async (EvrakIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (Dogrula(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            var x = new Evrak { Yon = i.Yon, OlusturanId = h.User.Id() };
            Uygula(x, i);

            await using var tx = await db.Database.BeginTransactionAsync();
            // Aynı anda iki kayıt aynı numarayı almasın
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4207)");
            x.Yil = Turkiye.Bugun().Year;
            x.Sira = (await db.Evraklar.Where(e => e.Yon == x.Yon && e.Yil == x.Yil).MaxAsync(e => (int?)e.Sira) ?? 0) + 1;
            db.Evraklar.Add(x);

            // Giden cevap yazısı: bağlı gelen evrak "cevaplandı" olur
            if (x.Yon == EvrakYonu.Giden && x.IlgiliEvrakId is not null
                && await db.Evraklar.FindAsync(x.IlgiliEvrakId) is { Yon: EvrakYonu.Gelen } gelen
                && gelen.Durum is EvrakDurumu.Kayitli or EvrakDurumu.Havalede)
            {
                gelen.Durum = EvrakDurumu.Cevaplandi;
            }
            log.Ekle("Olusturdu", "Evrak", x.Id, x.KayitNo);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(Detay(x));
        });

        g.MapPut("/{id:guid}", async (Guid id, EvrakIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Evraklar.Include(e => e.HavaleEdilen).Include(e => e.Ekler).FirstOrDefaultAsync(e => e.Id == id);
            if (x is null) return Results.NotFound();
            if (!GorebilirMi(x, h)) return Results.Forbid();
            if (Dogrula(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            Uygula(x, i);
            log.Ekle("Guncelledi", "Evrak", x.Id, x.KayitNo);
            await db.SaveChangesAsync();
            return Results.Ok(Detay(x));
        });

        // Havale: evrakı bir kişiye yönlendir; telefonuna bildirim gider
        g.MapPost("/{id:guid}/havale", async (Guid id, HavaleIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Evraklar.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (x.Durum == EvrakDurumu.Kapandi) return Results.Problem("Kapanmış evrak havale edilemez.", statusCode: 409);
            var k = await db.Kullanicilar.FindAsync(i.KullaniciId);
            if (k is not { Aktif: true }) return Results.Problem("Seçilen kişi aktif bir kullanıcı değil.", statusCode: 400);
            x.HavaleEdilenId = k.Id; x.HavaleNotu = i.Not?.Trim(); x.HavaleTarihi = DateTime.UtcNow;
            if (x.Durum == EvrakDurumu.Kayitli) x.Durum = EvrakDurumu.Havalede;
            db.Bildirimler.Add(new Bildirim
            {
                KullaniciId = k.Id, Tur = "Evrak", IlgiliId = x.Id,
                Baslik = $"Size evrak havale edildi · {x.KayitNo}",
                Metin = (x.Gizli ? "Gizli evrak" : $"{x.Kurum}: {x.Konu}") + (string.IsNullOrWhiteSpace(i.Not) ? "" : $" — Not: {i.Not.Trim()}")
                        + (x.SonCevapTarihi is { } t ? $" (son cevap {t.ToString("d MMMM", Tr)})" : ""),
            });
            log.Ekle("HavaleEtti", "Evrak", x.Id, $"{x.KayitNo} → {k.AdSoyad}");
            await db.SaveChangesAsync();
            return Results.Ok(new { x.Id, x.Durum });
        });

        g.MapPost("/{id:guid}/kapat", async (Guid id, KapatIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Evraklar.FindAsync(id);
            if (x is null) return Results.NotFound();
            x.Durum = EvrakDurumu.Kapandi;
            x.KapanisNotu = i.Not?.Trim();
            log.Ekle("Kapatti", "Evrak", x.Id, x.KayitNo);
            await db.SaveChangesAsync();
            return Results.Ok(new { x.Id, x.Durum });
        });

        g.MapPost("/{id:guid}/yeniden-ac", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Evraklar.FindAsync(id);
            if (x is null) return Results.NotFound();
            x.Durum = x.HavaleEdilenId is null ? EvrakDurumu.Kayitli : EvrakDurumu.Havalede;
            log.Ekle("YenidenActi", "Evrak", x.Id, x.KayitNo);
            await db.SaveChangesAsync();
            return Results.Ok(new { x.Id, x.Durum });
        });

        // ---------- Ekler (taranmış evrak) ----------
        g.MapPost("/{id:guid}/ek", async (Guid id, IFormFile dosya, HttpContext h, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var x = await db.Evraklar.FindAsync([id], ct);
            if (x is null) return Results.NotFound();
            if (!ToplantiEndpoints.TaramaTurleri.Contains(dosya.ContentType)) return Results.Problem("PDF, JPG veya PNG yükleyin.", statusCode: 415);
            if (dosya.Length is 0 or > 25 * 1024 * 1024) return Results.Problem("Dosya en fazla 25 MB olabilir.", statusCode: 413);
            if (await db.EvrakEkleri.CountAsync(e => e.EvrakId == id, ct) >= 20) return Results.Problem("Bir evraka en fazla 20 ek yüklenebilir.", statusCode: 409);
            var ek = new EvrakEki
            {
                EvrakId = id, Ad = Path.GetFileName(dosya.FileName), IcerikTipi = dosya.ContentType, Boyut = dosya.Length,
                YukleyenId = h.User.Id(), DosyaYolu = await depo.KaydetAsync(id, dosya, ct),
            };
            db.EvrakEkleri.Add(ek);
            log.Ekle("EkYukledi", "Evrak", id, ek.Ad);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { ek.Id, ek.Ad, ek.IcerikTipi, ek.Boyut, ek.YuklemeTarihi });
        }).DisableAntiforgery().WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(30 * 1024 * 1024));

        g.MapGet("/ek/{ekId:guid}", async (Guid ekId, HttpContext h, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var ek = await db.EvrakEkleri.FindAsync(ekId);
            if (ek is null) return Results.NotFound();
            var x = await db.Evraklar.FindAsync(ek.EvrakId);
            if (x is null || !GorebilirMi(x, h)) return Results.Forbid();
            if (x.Gizli) { log.Ekle("EkActi", "Evrak", x.Id, ek.Ad); await db.SaveChangesAsync(); }
            var yol = depo.TamYol(ek.DosyaYolu);
            return File.Exists(yol) ? Results.File(yol, ek.IcerikTipi, ek.Ad) : Results.NotFound();
        });

        g.MapDelete("/ek/{ekId:guid}", async (Guid ekId, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var ek = await db.EvrakEkleri.FindAsync(ekId);
            if (ek is null) return Results.NotFound();
            db.EvrakEkleri.Remove(ek);
            depo.Sil(ek.DosyaYolu);
            log.Ekle("EkSildi", "Evrak", ek.EvrakId, ek.Ad);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("Yonetici");

        // Havale için seçilebilecek kişiler (ofis kullanıcıları)
        g.MapGet("/havale-kisileri", async (AppDbContext db) =>
            await db.Kullanicilar.Where(k => k.Aktif && k.Rol != Rol.SahaPersoneli)
                .OrderBy(k => k.AdSoyad).Select(k => new { k.Id, k.AdSoyad, k.Rol, k.Unvan }).ToListAsync());
    }

    private static bool YoneticiMi(HttpContext h) => h.User.IsInRole(nameof(Rol.Admin)) || h.User.IsInRole(nameof(Rol.Baskan));

    private static bool GorebilirMi(Evrak x, HttpContext h) =>
        !x.Gizli || YoneticiMi(h) || x.HavaleEdilenId == h.User.Id() || x.OlusturanId == h.User.Id();

    private static string No(EvrakYonu yon, int yil, int sira) => $"{(yon == EvrakYonu.Gelen ? "GLN" : "GDN")}-{yil}/{sira:D4}";

    private static string? Dogrula(EvrakIstegi i)
    {
        if (string.IsNullOrWhiteSpace(i.Kurum)) return i.Yon == EvrakYonu.Gelen ? "Gönderen kurumu yazın." : "Gönderilen kurumu yazın.";
        if (string.IsNullOrWhiteSpace(i.Konu)) return "Konuyu yazın.";
        if (i.CevapGerekli && i.SonCevapTarihi is null) return "Cevap gerekiyorsa son cevap tarihini seçin.";
        return null;
    }

    private static void Uygula(Evrak x, EvrakIstegi i)
    {
        x.BelgeTarihi = i.BelgeTarihi; x.BelgeSayisi = Bos(i.BelgeSayisi);
        x.Kurum = i.Kurum.Trim().ToUpper(Tr); x.Konu = i.Konu.Trim(); x.Ozet = Bos(i.Ozet);
        x.DosyaKodu = Bos(i.DosyaKodu); x.TeslimSekli = Bos(i.TeslimSekli); x.Ivedilik = i.Ivedilik; x.Gizli = i.Gizli;
        x.CevapGerekli = i.Yon == EvrakYonu.Gelen && i.CevapGerekli;
        x.SonCevapTarihi = x.CevapGerekli ? i.SonCevapTarihi : null;
        x.IlgiliEvrakId = i.IlgiliEvrakId; x.ResmiYaziId = i.ResmiYaziId;
    }

    private static string? Bos(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static object Ozet(Evrak x, int ekSayisi, HttpContext h)
    {
        var gizle = !GorebilirMi(x, h);
        var bugun = Turkiye.Bugun();
        return new
        {
            x.Id, x.KayitNo, x.Yon, x.KayitTarihi, x.BelgeTarihi, BelgeSayisi = gizle ? null : x.BelgeSayisi,
            x.Kurum, Konu = gizle ? "🔒 Gizli evrak" : x.Konu, x.Ivedilik, x.Gizli, x.CevapGerekli, x.SonCevapTarihi, x.Durum,
            HavaleEdilen = x.HavaleEdilen?.AdSoyad, x.DosyaKodu, EkSayisi = ekSayisi,
            Geciken = x.CevapGerekli && x.SonCevapTarihi < bugun && x.Durum is EvrakDurumu.Kayitli or EvrakDurumu.Havalede,
        };
    }

    private static object Detay(Evrak x) => new
    {
        x.Id, x.KayitNo, x.Yon, x.Yil, x.Sira, x.KayitTarihi, x.BelgeTarihi, x.BelgeSayisi, x.Kurum, x.Konu, x.Ozet, x.DosyaKodu,
        x.TeslimSekli, x.Ivedilik, x.Gizli, x.CevapGerekli, x.SonCevapTarihi, x.Durum, x.HavaleEdilenId,
        HavaleEdilen = x.HavaleEdilen?.AdSoyad, x.HavaleNotu, x.HavaleTarihi, x.IlgiliEvrakId, x.ResmiYaziId, x.KapanisNotu,
        Ekler = x.Ekler.OrderBy(e => e.YuklemeTarihi).Select(e => new { e.Id, e.Ad, e.IcerikTipi, e.Boyut, e.YuklemeTarihi }),
    };
}
