using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record GirisIstegi(string KullaniciAdi, string Sifre);
public record SifreDegistirIstegi(string EskiSifre, string YeniSifre);
public record KullaniciOlusturIstegi(string KullaniciAdi, string AdSoyad, string? Telefon, Rol Rol, PersonelTipi PersonelTipi, string? KanGrubu = null);
public record KullaniciGuncelleIstegi(string AdSoyad, string? Telefon, Rol Rol, PersonelTipi PersonelTipi, bool Aktif, string? KanGrubu = null);

public static class KullaniciEndpoints
{
    public static object Ozet(Kullanici k) => new
    {
        k.Id, k.KullaniciAdi, k.AdSoyad, k.Telefon, k.Rol, k.PersonelTipi, k.Aktif, k.KartNo, k.KanGrubu, k.SifreDegismeli, k.SonGirisTarihi
    };

    public static void Map(WebApplication app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Giriş");

        auth.MapPost("/giris", async (GirisIstegi i, AppDbContext db, TokenServisi ts, IslemKaydedici log) =>
        {
            var ad = (i.KullaniciAdi ?? "").Trim().ToLower();
            var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciAdi == ad);
            if (k is null || !k.Aktif || !Sifre.Dogrula(k, i.Sifre ?? ""))
            {
                log.Ekle("BasarisizGiris", "Kullanici", null, ad);
                await db.SaveChangesAsync();
                return Results.Problem("Kullanıcı adı veya şifre hatalı.", statusCode: 401);
            }
            k.SonGirisTarihi = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(new { token = ts.Uret(k), kullanici = Ozet(k) });
        }).AllowAnonymous().RequireRateLimiting("giris");

        auth.MapGet("/ben", async (HttpContext h, AppDbContext db) =>
        {
            var k = await db.Kullanicilar.FindAsync(h.User.Id());
            return k is null ? Results.Unauthorized() : Results.Ok(Ozet(k));
        }).RequireAuthorization();

        auth.MapPost("/sifre-degistir", async (SifreDegistirIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(h.User.Id());
            if (k is null || !Sifre.Dogrula(k, i.EskiSifre)) return Results.Problem("Mevcut şifre hatalı.", statusCode: 400);
            if (i.YeniSifre.Length < 8) return Results.Problem("Yeni şifre en az 8 karakter olmalı.", statusCode: 400);
            k.SifreHash = Sifre.Hashle(k, i.YeniSifre);
            k.SifreDegismeli = false;
            log.Ekle("SifreDegistirdi", "Kullanici", k.Id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        // QR kartı okutulunca kimin olduğunu gösterir
        app.MapGet("/api/kart/{kartNo}", async (string kartNo, AppDbContext db) =>
        {
            var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KartNo == kartNo);
            return k is null
                ? Results.NotFound()
                : Results.Ok(new { k.AdSoyad, k.PersonelTipi, k.Aktif, k.KartNo });
        }).RequireAuthorization("Ofis").WithTags("Kullanıcılar");

        var g = app.MapGroup("/api/kullanicilar").WithTags("Kullanıcılar");

        g.MapGet("/", async (AppDbContext db) =>
            (await db.Kullanicilar.OrderBy(x => x.AdSoyad).ToListAsync()).Select(Ozet))
            .RequireAuthorization("Yonetici");

        // Görev atarken seçilecek saha personeli + üzerindeki açık görev sayısı
        g.MapGet("/saha", async (AppDbContext db) =>
        {
            var acik = new[] { GorevDurumu.Atandi, GorevDurumu.Ustlenildi, GorevDurumu.Basladi };
            return await db.Kullanicilar
                .Where(x => x.Aktif && x.Rol == Rol.SahaPersoneli)
                .OrderBy(x => x.AdSoyad)
                .Select(x => new
                {
                    x.Id, x.AdSoyad, x.Telefon, x.PersonelTipi,
                    AcikGorev = db.Gorevler.Count(gv => gv.AtananPersonelId == x.Id && acik.Contains(gv.Durum))
                }).ToListAsync();
        }).RequireAuthorization("GorevYonetim");

        g.MapPost("/", async (KullaniciOlusturIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var ad = i.KullaniciAdi.Trim().ToLower();
            if (await db.Kullanicilar.AnyAsync(x => x.KullaniciAdi == ad))
                return Results.Problem("Bu kullanıcı adı kullanılıyor.", statusCode: 409);
            var k = new Kullanici
            {
                KullaniciAdi = ad, AdSoyad = i.AdSoyad.Trim(), Telefon = i.Telefon,
                Rol = i.Rol, PersonelTipi = i.PersonelTipi, SifreDegismeli = true, KanGrubu = KanUyumu.Normallestir(i.KanGrubu),
                KartNo = i.Rol == Rol.SahaPersoneli ? await YeniKartNoAsync(db) : null,
            };
            var gecici = Sifre.GeciciUret();
            k.SifreHash = Sifre.Hashle(k, gecici);
            db.Kullanicilar.Add(k);
            log.Ekle("Olusturdu", "Kullanici", k.Id, $"{k.KullaniciAdi} / {k.Rol}");
            await db.SaveChangesAsync();
            return Results.Ok(new { kullanici = Ozet(k), geciciSifre = gecici });
        }).RequireAuthorization("Yonetici");

        g.MapPut("/{id:guid}", async (Guid id, KullaniciGuncelleIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(id);
            if (k is null) return Results.NotFound();
            k.AdSoyad = i.AdSoyad.Trim(); k.Telefon = i.Telefon; k.Rol = i.Rol;
            k.PersonelTipi = i.PersonelTipi; k.Aktif = i.Aktif; k.KanGrubu = KanUyumu.Normallestir(i.KanGrubu);
            if (k.Rol == Rol.SahaPersoneli && k.KartNo is null) k.KartNo = await YeniKartNoAsync(db);
            log.Ekle("Guncelledi", "Kullanici", k.Id, $"rol={k.Rol} aktif={k.Aktif}");
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(k));
        }).RequireAuthorization("Yonetici");

        g.MapPost("/{id:guid}/sifre-sifirla", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(id);
            if (k is null) return Results.NotFound();
            var gecici = Sifre.GeciciUret();
            k.SifreHash = Sifre.Hashle(k, gecici);
            k.SifreDegismeli = true;
            log.Ekle("SifreSifirladi", "Kullanici", k.Id);
            await db.SaveChangesAsync();
            return Results.Ok(new { geciciSifre = gecici });
        }).RequireAuthorization("Yonetici");
    }

    /// <summary>Gönüllü kartı numarası: CKR-000123 biçiminde (QR koduna bu yazılır).</summary>
    public static async Task<string> YeniKartNoAsync(AppDbContext db)
    {
        var sayi = await db.Kullanicilar.CountAsync(x => x.KartNo != null) + 1;
        string no;
        do { no = $"CKR-{sayi++:D6}"; } while (await db.Kullanicilar.AnyAsync(x => x.KartNo == no));
        return no;
    }
}
