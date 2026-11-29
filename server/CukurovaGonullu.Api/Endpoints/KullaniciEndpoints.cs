using System.Security.Cryptography;
using System.Text;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record GirisIstegi(string KullaniciAdi, string Sifre);
public record SifreDegistirIstegi(string EskiSifre, string YeniSifre);
public record KullaniciOlusturIstegi(string KullaniciAdi, string AdSoyad, string? Telefon, Rol Rol, PersonelTipi PersonelTipi, string? KanGrubu = null, string? Eposta = null);
public record KayitIstegi(string AdSoyad, string KullaniciAdi, string? Telefon, string? Unvan, Rol IstenenRol, string Sifre, string? KurulumKodu, string? Eposta = null);
public record KullaniciOnayIstegi(Rol? Rol);
public record KullaniciGuncelleIstegi(string AdSoyad, string? Telefon, Rol Rol, PersonelTipi PersonelTipi, bool Aktif, string? KanGrubu = null, string? Eposta = null);
public record DogrulaIstegi(Guid DogrulamaId, string Kod);
public record KodYenidenIstegi(Guid DogrulamaId);
public record EpostaIstegi(string Eposta);
public record SifreUnuttumIstegi(string KullaniciAdi);
public record SifreYenileIstegi(Guid DogrulamaId, string Kod, string YeniSifre);

public static class KullaniciEndpoints
{
    public static bool EpostaGecerli(string? e) =>
        !string.IsNullOrWhiteSpace(e) && System.Text.RegularExpressions.Regex.IsMatch(e.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$");

    public static object Ozet(Kullanici k) => new
    {
        k.Id, k.KullaniciAdi, k.AdSoyad, k.Telefon, k.Eposta, k.Rol, k.Unvan, k.PersonelTipi, k.Aktif, k.OnayBekliyor, k.KartNo, k.KanGrubu, k.SifreDegismeli, k.SonGirisTarihi, k.OlusturmaTarihi,
        FotoVar = k.FotoYolu != null, k.FotoTarihi
    };

    private static async Task<IResult> FotoKaydetAsync(Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct)
    {
        var k = await db.Kullanicilar.FindAsync([id], ct);
        if (k is null) return Results.NotFound();
        if (!MedyaDeposu.ProfilTurleri.Contains(dosya.ContentType))
            return Results.Problem("Fotoğraf JPG, PNG veya WEBP olmalı.", statusCode: 415);
        if (dosya.Length == 0 || dosya.Length > MedyaDeposu.ProfilMaxBayt)
            return Results.Problem("Fotoğraf en fazla 5 MB olabilir.", statusCode: 413);
        k.FotoYolu = await depo.ProfilKaydetAsync(k.Id, dosya, k.FotoYolu, ct);
        k.FotoTarihi = DateTime.UtcNow;
        log.Ekle("FotoGuncelledi", "Kullanici", k.Id);
        await db.SaveChangesAsync(ct);
        return Results.Ok(Ozet(k));
    }

    private static async Task<IResult> FotoSilAsync(Guid id, AppDbContext db, MedyaDeposu depo)
    {
        var k = await db.Kullanicilar.FindAsync(id);
        if (k is null) return Results.NotFound();
        depo.Sil(k.FotoYolu);
        k.FotoYolu = null; k.FotoTarihi = null;
        await db.SaveChangesAsync();
        return Results.Ok(Ozet(k));
    }

    public static void Map(WebApplication app)
    {
        // Profil fotoğrafını göster: kişinin kendisi veya ofis görebilir
        app.MapGet("/api/kullanicilar/{id:guid}/foto", async (Guid id, HttpContext h, AppDbContext db, MedyaDeposu depo) =>
        {
            if (h.User.Id() != id && !h.User.OfisRoluMu()) return Results.Forbid();
            var k = await db.Kullanicilar.FindAsync(id);
            if (k?.FotoYolu is null) return Results.NotFound();
            var yol = depo.TamYol(k.FotoYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            var tur = Path.GetExtension(yol) switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
            h.Response.Headers.CacheControl = "private, max-age=86400";
            return Results.File(yol, tur);
        }).RequireAuthorization().WithTags("Kullanıcılar");

        var auth = app.MapGroup("/api/auth").WithTags("Giriş");

        auth.MapPost("/giris", async (GirisIstegi i, AppDbContext db, TokenServisi ts, IslemKaydedici log, EpostaServisi eposta) =>
        {
            var ad = (i.KullaniciAdi ?? "").Trim().ToLower();
            var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciAdi == ad);
            if (k is not null && k.OnayBekliyor && Sifre.Dogrula(k, i.Sifre ?? ""))
                return Results.Problem("Kaydınız alındı; yönetici onayından sonra giriş yapabilirsiniz.", statusCode: 403);
            if (k is null || !k.Aktif || !Sifre.Dogrula(k, i.Sifre ?? ""))
            {
                log.Ekle("BasarisizGiris", "Kullanici", null, ad);
                await db.SaveChangesAsync();
                return Results.Problem("Kullanıcı adı veya şifre hatalı.", statusCode: 401);
            }
            // İki adımlı doğrulama: e-postaya 6 haneli kod
            if (eposta.Hazir && !string.IsNullOrWhiteSpace(k.Eposta))
            {
                var kod = EpostaServisi.YeniKod();
                var d = new DogrulamaKodu { KullaniciId = k.Id, KodOzeti = EpostaServisi.Ozet(kod), SonGecerlilik = DateTime.UtcNow.AddMinutes(5) };
                db.DogrulamaKodlari.Add(d);
                await db.SaveChangesAsync();
                if (!await eposta.KodGonderAsync(k.Eposta!, k.AdSoyad, kod))
                    return Results.Problem("Doğrulama kodu e-postayla gönderilemedi. Biraz sonra tekrar deneyin veya yöneticinize haber verin.", statusCode: 503);
                return Results.Ok(new { dogrulamaGerekli = true, dogrulamaId = d.Id, eposta = EpostaServisi.Maskele(k.Eposta!) });
            }
            if (eposta.Zorunlu)
                return Results.Problem("Hesabınızda e-posta adresi tanımlı olmadığı için doğrulama kodu gönderilemiyor. Şube yöneticinizden e-postanızı eklemesini isteyin.", statusCode: 403);

            k.SonGirisTarihi = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(new
            {
                token = ts.Uret(k), kullanici = Ozet(k),
                uyari = eposta.Hazir ? "Hesabınızda e-posta adresi yok. Güvenliğiniz için profilinizden e-posta ekleyin; yakında girişte doğrulama kodu zorunlu olacak." : null,
            });
        }).AllowAnonymous().RequireRateLimiting("giris");

        auth.MapPost("/dogrula", async (DogrulaIstegi i, AppDbContext db, TokenServisi ts, IslemKaydedici log) =>
        {
            var d = await db.DogrulamaKodlari.FindAsync(i.DogrulamaId);
            if (d is null || d.Kullanildi || d.SonGecerlilik < DateTime.UtcNow || d.Amac != "")
                return Results.Problem("Kodun süresi doldu. Lütfen tekrar giriş yapın.", statusCode: 401);
            if (d.Deneme >= 5)
                return Results.Problem("Çok fazla hatalı deneme. Lütfen tekrar giriş yapın.", statusCode: 401);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(EpostaServisi.Ozet((i.Kod ?? "").Trim())), Encoding.UTF8.GetBytes(d.KodOzeti)))
            {
                d.Deneme++;
                log.Ekle("HataliKod", "Kullanici", d.KullaniciId, $"{d.Deneme}. deneme");
                await db.SaveChangesAsync();
                return Results.Problem($"Kod hatalı. Kalan deneme: {5 - d.Deneme}", statusCode: 401);
            }
            var k = await db.Kullanicilar.FindAsync(d.KullaniciId);
            if (k is not { Aktif: true }) return Results.Problem("Hesap kullanılamıyor.", statusCode: 401);
            d.Kullanildi = true;
            k.SonGirisTarihi = DateTime.UtcNow;
            // Eski kodları temizle
            await db.DogrulamaKodlari.Where(x => x.SonGecerlilik < DateTime.UtcNow.AddDays(-1)).ExecuteDeleteAsync();
            await db.SaveChangesAsync();
            return Results.Ok(new { token = ts.Uret(k), kullanici = Ozet(k) });
        }).AllowAnonymous().RequireRateLimiting("giris");

        auth.MapPost("/kod-yeniden", async (KodYenidenIstegi i, AppDbContext db, EpostaServisi eposta) =>
        {
            var d = await db.DogrulamaKodlari.FindAsync(i.DogrulamaId);
            if (d is null || d.Kullanildi) return Results.Problem("Lütfen tekrar giriş yapın.", statusCode: 401);
            if (d.Gonderim >= 3) return Results.Problem("En fazla 3 kez kod gönderilebilir. Lütfen tekrar giriş yapın.", statusCode: 429);
            var k = await db.Kullanicilar.FindAsync(d.KullaniciId);
            if (k?.Eposta is null) return Results.Problem("E-posta adresi yok.", statusCode: 400);
            var kod = EpostaServisi.YeniKod();
            d.KodOzeti = EpostaServisi.Ozet(kod); d.SonGecerlilik = DateTime.UtcNow.AddMinutes(5); d.Deneme = 0; d.Gonderim++;
            await db.SaveChangesAsync();
            return await eposta.KodGonderAsync(k.Eposta, k.AdSoyad, kod, d.Amac == "Sifre")
                ? Results.Ok(new { eposta = EpostaServisi.Maskele(k.Eposta) })
                : Results.Problem("Kod gönderilemedi.", statusCode: 503);
        }).AllowAnonymous().RequireRateLimiting("giris");

        // ---- Şifremi unuttum: kayıtlı e-postaya kod, kodla yeni şifre ----
        auth.MapPost("/sifre-unuttum", async (SifreUnuttumIstegi i, AppDbContext db, EpostaServisi eposta, IslemKaydedici log) =>
        {
            if (!eposta.Hazir)
                return Results.Problem("E-posta gönderimi kurulu değil. Şifrenizi şube yöneticinizden sıfırlamasını isteyin.", statusCode: 503);
            var ad = (i.KullaniciAdi ?? "").Trim().ToLower();
            var k = ad.Length == 0 ? null : await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciAdi == ad && x.Aktif && !x.OnayBekliyor);
            if (k is null)
                return Results.Problem("Bu kullanıcı adıyla aktif bir hesap bulunamadı.", statusCode: 404);
            if (string.IsNullOrWhiteSpace(k.Eposta))
                return Results.Problem("Hesabınızda e-posta adresi tanımlı değil. Şifrenizi şube yöneticinizden sıfırlamasını isteyin.", statusCode: 400);
            // Aynı kişi için 15 dakikada en fazla 3 istek
            var sinir = DateTime.UtcNow.AddMinutes(-15);
            if (await db.DogrulamaKodlari.CountAsync(x => x.KullaniciId == k.Id && x.Amac == "Sifre" && x.OlusturmaTarihi > sinir) >= 3)
                return Results.Problem("Çok fazla istek yapıldı. 15 dakika sonra tekrar deneyin.", statusCode: 429);
            var kod = EpostaServisi.YeniKod();
            var d = new DogrulamaKodu { KullaniciId = k.Id, KodOzeti = EpostaServisi.Ozet(kod), SonGecerlilik = DateTime.UtcNow.AddMinutes(5), Amac = "Sifre" };
            db.DogrulamaKodlari.Add(d);
            log.Ekle("SifreKoduIstedi", "Kullanici", k.Id);
            await db.SaveChangesAsync();
            if (!await eposta.KodGonderAsync(k.Eposta!, k.AdSoyad, kod, sifreSifirlama: true))
                return Results.Problem("Kod e-postayla gönderilemedi. Biraz sonra tekrar deneyin.", statusCode: 503);
            return Results.Ok(new { dogrulamaId = d.Id, eposta = EpostaServisi.Maskele(k.Eposta!) });
        }).AllowAnonymous().RequireRateLimiting("giris");

        auth.MapPost("/sifre-yenile", async (SifreYenileIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var d = await db.DogrulamaKodlari.FindAsync(i.DogrulamaId);
            if (d is null || d.Kullanildi || d.SonGecerlilik < DateTime.UtcNow || d.Amac != "Sifre")
                return Results.Problem("Kodun süresi doldu. Lütfen yeniden kod isteyin.", statusCode: 400);
            if (d.Deneme >= 5)
                return Results.Problem("Çok fazla hatalı deneme. Lütfen yeniden kod isteyin.", statusCode: 400);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(EpostaServisi.Ozet((i.Kod ?? "").Trim())), Encoding.UTF8.GetBytes(d.KodOzeti)))
            {
                d.Deneme++;
                log.Ekle("HataliKod", "Kullanici", d.KullaniciId, $"şifre yenileme · {d.Deneme}. deneme");
                await db.SaveChangesAsync();
                return Results.Problem($"Kod hatalı. Kalan deneme: {5 - d.Deneme}", statusCode: 400);
            }
            if ((i.YeniSifre ?? "").Length < 8) return Results.Problem("Yeni şifre en az 8 karakter olmalı.", statusCode: 400);
            var k = await db.Kullanicilar.FindAsync(d.KullaniciId);
            if (k is not { Aktif: true }) return Results.Problem("Hesap kullanılamıyor.", statusCode: 400);
            k.SifreHash = Sifre.Hashle(k, i.YeniSifre!);
            k.SifreDegismeli = false;
            d.Kullanildi = true;
            // Bu kişinin bekleyen diğer şifre kodlarını da geçersiz kıl
            await db.DogrulamaKodlari.Where(x => x.KullaniciId == k.Id && x.Amac == "Sifre" && !x.Kullanildi && x.Id != d.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.Kullanildi, true));
            log.Ekle("SifreYeniledi", "Kullanici", k.Id, "e-posta koduyla");
            await db.SaveChangesAsync();
            return Results.Ok(new { kullaniciAdi = k.KullaniciAdi });
        }).AllowAnonymous().RequireRateLimiting("giris");

        // Kişi kendi e-postasını ekleyebilir/değiştirebilir
        auth.MapPut("/ben/eposta", async (EpostaIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (!EpostaGecerli(i.Eposta)) return Results.Problem("Geçerli bir e-posta adresi yazın.", statusCode: 400);
            var k = await db.Kullanicilar.FindAsync(h.User.Id());
            if (k is null) return Results.NotFound();
            k.Eposta = i.Eposta.Trim().ToLowerInvariant();
            log.Ekle("EpostaDegistirdi", "Kullanici", k.Id, EpostaServisi.Maskele(k.Eposta));
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(k));
        }).RequireAuthorization();

        auth.MapGet("/dogrulama-durumu", (EpostaServisi eposta) => new { hazir = eposta.Hazir, zorunlu = eposta.Zorunlu }).AllowAnonymous();

        // Giriş ekranı: hiç kullanıcı yoksa "ilk kurulum" modunda açılır
        auth.MapGet("/kurulum-durumu", async (AppDbContext db) =>
            Results.Ok(new { ilkKurulum = !await db.Kullanicilar.AnyAsync() })).AllowAnonymous();

        // Kayıt ol: ilk kayıt (kurulum koduyla) yönetici olur; sonrakiler onay bekler
        auth.MapPost("/kayit", async (KayitIstegi i, AppDbContext db, TokenServisi ts, IslemKaydedici log) =>
        {
            var hatalar = new Dictionary<string, string[]>();
            var ad = (i.KullaniciAdi ?? "").Trim().ToLower();
            if (string.IsNullOrWhiteSpace(i.AdSoyad) || i.AdSoyad.Trim().Length < 5) hatalar["adSoyad"] = ["Ad soyad yazın."];
            if (ad.Length < 3 || !ad.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))
                hatalar["kullaniciAdi"] = ["Kullanıcı adı en az 3 karakter olmalı; Türkçe karakter ve boşluk içermemeli (ör. ayse.kaya)."];
            if ((i.Sifre ?? "").Length < 8) hatalar["sifre"] = ["Şifre en az 8 karakter olmalı."];
            if (hatalar.Count > 0) return Results.ValidationProblem(hatalar);
            if (await db.Kullanicilar.AnyAsync(x => x.KullaniciAdi == ad))
                return Results.Problem("Bu kullanıcı adı alınmış, başka bir tane deneyin.", statusCode: 409);

            var ilk = !await db.Kullanicilar.AnyAsync();
            if (ilk && (i.KurulumKodu ?? "").Trim() != IlkKurulum.Kod)
                return Results.Problem("Kurulum kodu hatalı. Kod, sunucu kaydında \"İLK KURULUM\" satırında yazar (docker compose logs api).", statusCode: 403);

            var k = new Kullanici
            {
                KullaniciAdi = ad, AdSoyad = i.AdSoyad.Trim(), Telefon = i.Telefon?.Trim(), Unvan = i.Unvan?.Trim(),
                Eposta = EpostaGecerli(i.Eposta) ? i.Eposta!.Trim().ToLowerInvariant() : null,
                Rol = ilk ? Rol.Admin : (i.IstenenRol == Rol.Admin ? Rol.Sekreter : i.IstenenRol),
                PersonelTipi = i.IstenenRol == Rol.SahaPersoneli ? PersonelTipi.Gonullu : PersonelTipi.Daimi,
                Aktif = ilk, OnayBekliyor = !ilk,
            };
            k.SifreHash = Sifre.Hashle(k, i.Sifre!);
            db.Kullanicilar.Add(k);
            log.Ekle(ilk ? "IlkKurulum" : "KayitOldu", "Kullanici", k.Id, $"{k.KullaniciAdi} / {i.IstenenRol}");
            await db.SaveChangesAsync();

            return ilk
                ? Results.Ok(new { ilkKurulum = true, token = ts.Uret(k), kullanici = Ozet(k), mesaj = "Yönetici hesabınız oluşturuldu." })
                : Results.Ok(new { ilkKurulum = false, mesaj = "Kaydınız alındı. Yönetici veya şube başkanı onayladıktan sonra giriş yapabilirsiniz." });
        }).AllowAnonymous().RequireRateLimiting("basvuru");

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

        // ---- Profil fotoğrafı: herkes kendi fotoğrafını ekler ----
        auth.MapPost("/ben/foto", async (IFormFile dosya, HttpContext h, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
            await FotoKaydetAsync(h.User.Id(), dosya, db, depo, log, ct))
            .RequireAuthorization().DisableAntiforgery();
        auth.MapDelete("/ben/foto", async (HttpContext h, AppDbContext db, MedyaDeposu depo) =>
            await FotoSilAsync(h.User.Id(), db, depo)).RequireAuthorization();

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
            (await db.Kullanicilar.OrderByDescending(x => x.OnayBekliyor).ThenBy(x => x.AdSoyad).ToListAsync()).Select(Ozet))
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
                Eposta = EpostaGecerli(i.Eposta) ? i.Eposta!.Trim().ToLowerInvariant() : null,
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
            if (i.Eposta is not null) k.Eposta = EpostaGecerli(i.Eposta) ? i.Eposta.Trim().ToLowerInvariant() : null;
            k.PersonelTipi = i.PersonelTipi; k.Aktif = i.Aktif; if (i.Aktif) k.OnayBekliyor = false; k.KanGrubu = KanUyumu.Normallestir(i.KanGrubu);
            if (k.Rol == Rol.SahaPersoneli && k.KartNo is null) k.KartNo = await YeniKartNoAsync(db);
            log.Ekle("Guncelledi", "Kullanici", k.Id, $"rol={k.Rol} aktif={k.Aktif}");
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(k));
        }).RequireAuthorization("Yonetici");

        // Kayıt ekranından gelen hesabı onayla (rol değiştirilebilir) / reddet
        g.MapPost("/{id:guid}/onayla", async (Guid id, KullaniciOnayIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(id);
            if (k is null) return Results.NotFound();
            if (!k.OnayBekliyor) return Results.Problem("Bu hesap onay beklemiyor.", statusCode: 409);
            if (i.Rol is not null) k.Rol = i.Rol.Value;
            k.OnayBekliyor = false; k.Aktif = true;
            if (k.Rol == Rol.SahaPersoneli && k.KartNo is null) k.KartNo = await YeniKartNoAsync(db);
            log.Ekle("HesapOnayladi", "Kullanici", k.Id, $"{k.KullaniciAdi} / {k.Rol}");
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(k));
        }).RequireAuthorization("Yonetici");

        g.MapDelete("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var k = await db.Kullanicilar.FindAsync(id);
            if (k is null) return Results.NotFound();
            if (!k.OnayBekliyor) return Results.Problem("Yalnızca onay bekleyen kayıtlar silinebilir; diğer hesapları pasif yapın.", statusCode: 409);
            db.Kullanicilar.Remove(k);
            log.Ekle("KayitReddetti", "Kullanici", id, k.KullaniciAdi);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("Yonetici");

        // Ofis bir personelin fotoğrafını ekleyebilir / kaldırabilir
        g.MapPost("/{id:guid}/foto", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
            await FotoKaydetAsync(id, dosya, db, depo, log, ct)).RequireAuthorization("GorevYonetim").DisableAntiforgery();
        g.MapDelete("/{id:guid}/foto", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
            await FotoSilAsync(id, db, depo)).RequireAuthorization("GorevYonetim");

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
