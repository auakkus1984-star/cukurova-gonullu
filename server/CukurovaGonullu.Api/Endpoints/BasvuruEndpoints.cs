using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record BasvuruIstegi(
    string AdSoyad, string TcKimlikNo, string Telefon, string? Eposta, DateOnly? DogumTarihi,
    string? KanGrubu, string? Meslek, List<string>? Yetenekler, string? Musaitlik,
    string? Ilce, string? Mahalle, PersonelTipi BasvuruTipi, bool KvkkOnay);

public record OnayIstegi(string? KullaniciAdi, string? Not);
public record RedIstegi(string? Not);

public static class BasvuruEndpoints
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/basvurular").WithTags("Gönüllü başvuruları");

        // APK'dan herkese açık başvuru
        g.MapPost("/", async (BasvuruIstegi i, AppDbContext db) =>
        {
            var hatalar = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(i.AdSoyad) || i.AdSoyad.Trim().Length < 5) hatalar["adSoyad"] = ["Ad soyad giriniz."];
            if (!TcKimlik.Gecerli(i.TcKimlikNo)) hatalar["tcKimlikNo"] = ["T.C. kimlik numarası geçersiz."];
            if (string.IsNullOrWhiteSpace(i.Telefon) || i.Telefon.Count(char.IsDigit) < 10) hatalar["telefon"] = ["Telefon numarası geçersiz."];
            if (!i.KvkkOnay) hatalar["kvkkOnay"] = ["KVKK aydınlatma metnini onaylamanız gerekir."];
            if (i.BasvuruTipi == PersonelTipi.Daimi) hatalar["basvuruTipi"] = ["Başvuru tipi gönüllü veya dış personel olmalı."];
            if (hatalar.Count > 0) return Results.ValidationProblem(hatalar);

            if (await db.Basvurular.AnyAsync(x => x.TcKimlikNo == i.TcKimlikNo && x.Durum == BasvuruDurumu.Bekliyor))
                return Results.Problem("Bu T.C. kimlik numarasıyla incelenmeyi bekleyen bir başvuru zaten var.", statusCode: 409);

            var b = new GonulluBasvuru
            {
                AdSoyad = i.AdSoyad.Trim(), TcKimlikNo = i.TcKimlikNo, Telefon = i.Telefon.Trim(), Eposta = i.Eposta?.Trim(),
                DogumTarihi = i.DogumTarihi, KanGrubu = i.KanGrubu, Meslek = i.Meslek,
                Yetenekler = (i.Yetenekler ?? new()).Where(y => !string.IsNullOrWhiteSpace(y)).Select(y => y.Trim()).Distinct().Take(20).ToList(),
                Musaitlik = i.Musaitlik, Ilce = i.Ilce, Mahalle = i.Mahalle, BasvuruTipi = i.BasvuruTipi,
                KvkkOnay = true, KvkkOnayTarihi = DateTime.UtcNow,
            };
            db.Basvurular.Add(b);
            await db.SaveChangesAsync();
            return Results.Ok(new { b.Id, mesaj = "Başvurunuz alındı. Şubemiz inceledikten sonra size dönüş yapılacaktır." });
        }).AllowAnonymous().RequireRateLimiting("basvuru");

        // Liste: T.C. maskeli
        g.MapGet("/", async (BasvuruDurumu? durum, string? yetenek, AppDbContext db) =>
        {
            var q = db.Basvurular.AsQueryable();
            if (durum is not null) q = q.Where(x => x.Durum == durum);
            if (!string.IsNullOrWhiteSpace(yetenek)) q = q.Where(x => x.Yetenekler.Contains(yetenek));
            var liste = await q.OrderByDescending(x => x.BasvuruTarihi).Take(500).ToListAsync();
            return liste.Select(x => new
            {
                x.Id, x.AdSoyad, TcKimlikNo = TcKimlik.Maskele(x.TcKimlikNo), x.Telefon, x.Meslek, x.Yetenekler,
                x.Musaitlik, x.Ilce, x.Mahalle, x.BasvuruTipi, x.Durum, x.BasvuruTarihi
            });
        }).RequireAuthorization("Ofis");

        // Detay: tam bilgi, görüntüleme kayıt altına alınır
        g.MapGet("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.Basvurular.FindAsync(id);
            if (b is null) return Results.NotFound();
            log.Ekle("Goruntuledi", "GonulluBasvuru", id);
            await db.SaveChangesAsync();
            return Results.Ok(b);
        }).RequireAuthorization("GorevYonetim");

        // Onay: saha personeli hesabı + gönüllü kartı açılır, geçici şifre bir kez gösterilir
        g.MapPost("/{id:guid}/onayla", async (Guid id, OnayIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.Basvurular.FindAsync(id);
            if (b is null) return Results.NotFound();
            if (b.Durum != BasvuruDurumu.Bekliyor) return Results.Problem("Başvuru zaten incelenmiş.", statusCode: 409);

            var kadi = string.IsNullOrWhiteSpace(i.KullaniciAdi) ? KullaniciAdiOner(b.AdSoyad) : i.KullaniciAdi.Trim().ToLower();
            var aday = kadi; var n = 2;
            while (await db.Kullanicilar.AnyAsync(x => x.KullaniciAdi == aday)) aday = $"{kadi}{n++}";

            var k = new Kullanici
            {
                KullaniciAdi = aday, AdSoyad = b.AdSoyad, Telefon = b.Telefon,
                Eposta = KullaniciEndpoints.EpostaGecerli(b.Eposta) ? b.Eposta!.Trim().ToLowerInvariant() : null,
                Rol = Rol.SahaPersoneli, PersonelTipi = b.BasvuruTipi, SifreDegismeli = true, KanGrubu = KanUyumu.Normallestir(b.KanGrubu),
                KartNo = await KullaniciEndpoints.YeniKartNoAsync(db),
            };
            var gecici = Sifre.GeciciUret();
            k.SifreHash = Sifre.Hashle(k, gecici);
            db.Kullanicilar.Add(k);

            b.Durum = BasvuruDurumu.Onaylandi; b.IncelemeNotu = i.Not; b.InceleyenId = h.User.Id();
            b.IncelemeTarihi = DateTime.UtcNow; b.KullaniciId = k.Id;
            log.Ekle("Onayladi", "GonulluBasvuru", b.Id, k.KullaniciAdi);
            await db.SaveChangesAsync();
            return Results.Ok(new { kullaniciAdi = k.KullaniciAdi, geciciSifre = gecici, kartNo = k.KartNo });
        }).RequireAuthorization("GorevYonetim");

        g.MapPost("/{id:guid}/reddet", async (Guid id, RedIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.Basvurular.FindAsync(id);
            if (b is null) return Results.NotFound();
            if (b.Durum != BasvuruDurumu.Bekliyor) return Results.Problem("Başvuru zaten incelenmiş.", statusCode: 409);
            b.Durum = BasvuruDurumu.Reddedildi; b.IncelemeNotu = i.Not; b.InceleyenId = h.User.Id(); b.IncelemeTarihi = DateTime.UtcNow;
            log.Ekle("Reddetti", "GonulluBasvuru", b.Id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");
    }

    private static string KullaniciAdiOner(string adSoyad)
    {
        var harita = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u', ['i'] = 'i' };
        var parcalar = adSoyad.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Select(c => harita.TryGetValue(c, out var r) ? r : c).Where(char.IsAsciiLetterOrDigit).ToArray()))
            .Where(p => p.Length > 0).ToArray();
        return parcalar.Length switch
        {
            0 => "gonullu",
            1 => parcalar[0],
            _ => $"{parcalar[0]}.{parcalar[^1]}"
        };
    }
}
