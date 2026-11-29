using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record BasvuruIstegi(
    string AdSoyad, string TcKimlikNo, string Telefon, string? Eposta, DateOnly? DogumTarihi,
    string? KanGrubu, string? Meslek, List<string>? Yetenekler, string? Musaitlik,
    string? Ilce, string? Mahalle, PersonelTipi BasvuruTipi, bool KvkkOnay, Guid? EpostaDogrulamaId = null, string? EpostaKodu = null);
public record BasvuruKoduIstegi(string? AdSoyad, string? Eposta);

public record OnayIstegi(string? KullaniciAdi, string? Not);
public record RedIstegi(string? Not);

public static class BasvuruEndpoints
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/basvurular").WithTags("Gönüllü başvuruları");

        // APK'dan herkese açık başvuru
        g.MapPost("/", async (BasvuruIstegi i, AppDbContext db, EpostaServisi eposta, IslemKaydedici log, IConfiguration cfg) =>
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
            // E-posta kodu girildiyse önce o doğrulanır; hatalıysa başvuru kaydedilmez, kişi düzeltir
            var epostaDogrulandi = false;
            if (i.EpostaDogrulamaId is { } did && !string.IsNullOrWhiteSpace(i.EpostaKodu))
            {
                var ep = KullaniciEndpoints.EpostaGecerli(b.Eposta) ? b.Eposta!.Trim().ToLowerInvariant() : "";
                var d = await db.DogrulamaKodlari.FindAsync(did);
                if (d is null || d.Kullanildi || d.SonGecerlilik < DateTime.UtcNow || d.Amac != "Basvuru|" + ep || d.Deneme >= 5)
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["epostaKodu"] = ["E-posta kodunun süresi doldu veya adres değişti. Yeni kod isteyin."] });
                if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(EpostaServisi.Ozet(i.EpostaKodu.Trim())), Encoding.UTF8.GetBytes(d.KodOzeti)))
                {
                    d.Deneme++;
                    await db.SaveChangesAsync();
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["epostaKodu"] = [$"E-posta kodu hatalı. Kalan deneme: {5 - d.Deneme}"] });
                }
                d.Kullanildi = true;
                epostaDogrulandi = true;
            }

            db.Basvurular.Add(b);
            await db.SaveChangesAsync();

            // ---- Otomatik onay: yalnızca saha gönüllüsü, e-postası kodla doğrulanmış, geçmişi temiz başvurular ----
            var neden = await OtomatikOnayEngeliAsync(db, b, epostaDogrulandi);
            if (neden is null)
            {
                var (k, gecici) = await HesapAcAsync(db, b, null, "Otomatik onay (e-posta doğrulandı)", null);
                log.Ekle("OtomatikOnay", "GonulluBasvuru", b.Id, k.KullaniciAdi);
                await db.SaveChangesAsync();
                var site = "https://" + (cfg["Site:Adres"] is { Length: > 3 } a ? a : "kizilaycukurovagonullu.com.tr");
                if (await eposta.HesapBilgisiGonderAsync(k.Eposta!, k.AdSoyad, k.KullaniciAdi, gecici, k.KartNo, site))
                {
                    await YonetimeHaberVerAsync(db, eposta, b, k, site);
                    return Results.Ok(new { b.Id, otomatikOnay = true, kullaniciAdi = k.KullaniciAdi,
                        mesaj = $"Başvurunuz onaylandı! Kullanıcı adınız ve geçici şifreniz {EpostaServisi.Maskele(k.Eposta!)} adresine gönderildi." });
                }
                // E-posta gitmediyse hesabı geri al, başvuru elle onaya düşsün
                db.Kullanicilar.Remove(k);
                b.Durum = BasvuruDurumu.Bekliyor; b.KullaniciId = null; b.IncelemeNotu = null; b.IncelemeTarihi = null;
                log.Ekle("OtomatikOnayGeriAlindi", "GonulluBasvuru", b.Id, "hesap e-postası gönderilemedi");
                await db.SaveChangesAsync();
            }
            else if (neden != "")
            {
                log.Ekle("OtomatikOnayYok", "GonulluBasvuru", b.Id, neden);
                await db.SaveChangesAsync();
            }
            return Results.Ok(new { b.Id, otomatikOnay = false, mesaj = "Başvurunuz alındı. Şubemiz inceledikten sonra size dönüş yapılacaktır." });
        }).AllowAnonymous().RequireRateLimiting("basvuru");

        // Başvuru formunda e-posta doğrulama kodu (doğrulanırsa başvuru anında onaylanabilir)
        g.MapPost("/eposta-kodu", async (BasvuruKoduIstegi i, AppDbContext db, EpostaServisi eposta) =>
        {
            if (!eposta.Hazir) return Results.Problem("E-posta doğrulaması şu an kullanılamıyor; başvurunuzu yine de gönderebilirsiniz.", statusCode: 503);
            if (!KullaniciEndpoints.EpostaGecerli(i.Eposta)) return Results.Problem("Geçerli bir e-posta adresi yazın.", statusCode: 400);
            var ep = i.Eposta!.Trim().ToLowerInvariant();
            var amac = "Basvuru|" + ep;
            var sinir = DateTime.UtcNow.AddMinutes(-15);
            if (await db.DogrulamaKodlari.CountAsync(x => x.Amac == amac && x.OlusturmaTarihi > sinir) >= 3)
                return Results.Problem("Bu adrese çok fazla kod istendi. 15 dakika sonra tekrar deneyin.", statusCode: 429);
            var kod = EpostaServisi.YeniKod();
            var d = new DogrulamaKodu { KullaniciId = Guid.Empty, KodOzeti = EpostaServisi.Ozet(kod), SonGecerlilik = DateTime.UtcNow.AddMinutes(10), Amac = amac };
            db.DogrulamaKodlari.Add(d);
            await db.SaveChangesAsync();
            if (!await eposta.KodGonderAsync(ep, string.IsNullOrWhiteSpace(i.AdSoyad) ? "gönüllü adayımız" : i.AdSoyad.Trim(), kod, basvuru: true))
                return Results.Problem("Kod gönderilemedi. Adresi kontrol edin veya başvurunuzu kodsuz gönderin.", statusCode: 503);
            return Results.Ok(new { dogrulamaId = d.Id });
        }).AllowAnonymous().RequireRateLimiting("giris");

        // Otomatik onay ayarı (yalnızca yönetim)
        app.MapGet("/api/ayarlar/otomatik-onay", async (AppDbContext db) => new { acik = await OtomatikOnayAcikAsync(db) }).RequireAuthorization("GorevYonetim");
        app.MapPut("/api/ayarlar/otomatik-onay", async (OtomatikOnayAyari i, AppDbContext db, IslemKaydedici log) =>
        {
            var a = await db.Ayarlar.FindAsync(OtomatikOnayAnahtari);
            if (a is null) db.Ayarlar.Add(new Ayar { Anahtar = OtomatikOnayAnahtari, Deger = i.Acik ? "true" : "false" });
            else { a.Deger = i.Acik ? "true" : "false"; a.GuncellemeTarihi = DateTime.UtcNow; }
            log.Ekle("AyarDegisti", "Ayar", OtomatikOnayAnahtari, i.Acik ? "açık" : "kapalı");
            await db.SaveChangesAsync();
            return Results.Ok(new { acik = i.Acik });
        }).RequireAuthorization("Yonetici");

        // Otomatik onaylanan gönüllünün hesabını tek tuşla kapat
        g.MapPost("/{id:guid}/hesabi-kapat", async (Guid id, RedIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            var b = await db.Basvurular.FindAsync(id);
            if (b?.KullaniciId is not { } kid) return Results.NotFound();
            var k = await db.Kullanicilar.FindAsync(kid);
            if (k is null) return Results.NotFound();
            if (k.Rol != Rol.SahaPersoneli) return Results.Problem("Yalnızca saha personeli hesabı buradan kapatılabilir.", statusCode: 400);
            k.Aktif = false;
            b.Durum = BasvuruDurumu.Reddedildi; b.InceleyenId = h.User.Id(); b.IncelemeTarihi = DateTime.UtcNow;
            b.IncelemeNotu = "Onay sonrası hesap kapatıldı" + (string.IsNullOrWhiteSpace(i.Not) ? "" : ": " + i.Not.Trim());
            // Açık görevleri varsa iptal edilmez; ofis yeniden atamalı (kayıt kaybolmasın)
            log.Ekle("HesapKapatti", "Kullanici", k.Id, b.IncelemeNotu);
            await db.SaveChangesAsync();
            return Results.Ok(new { acikGorev = await db.Gorevler.CountAsync(x => x.AtananPersonelId == k.Id && (x.Durum == GorevDurumu.Atandi || x.Durum == GorevDurumu.Ustlenildi || x.Durum == GorevDurumu.Basladi)) });
        }).RequireAuthorization("GorevYonetim");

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
                x.Musaitlik, x.Ilce, x.Mahalle, x.BasvuruTipi, x.Durum, x.BasvuruTarihi,
                Otomatik = x.Durum == BasvuruDurumu.Onaylandi && x.InceleyenId == null && x.KullaniciId != null,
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

            var (k, gecici) = await HesapAcAsync(db, b, i.KullaniciAdi, i.Not, h.User.Id());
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

    public record OtomatikOnayAyari(bool Acik);
    private const string OtomatikOnayAnahtari = "otomatik-onay";

    public static async Task<bool> OtomatikOnayAcikAsync(AppDbContext db) =>
        await db.Ayarlar.FindAsync(OtomatikOnayAnahtari) is not { } a || a.Deger != "false"; // varsayılan: açık

    /// <summary>null = otomatik onaylanabilir; "" = sessizce elle onaya; dolu = neden (denetim izine yazılır).</summary>
    private static async Task<string?> OtomatikOnayEngeliAsync(AppDbContext db, GonulluBasvuru b, bool epostaDogrulandi)
    {
        if (!await OtomatikOnayAcikAsync(db)) return "";
        if (b.BasvuruTipi != PersonelTipi.Gonullu) return "dış personel başvurusu elle onaylanır";
        if (!epostaDogrulandi) return "";
        var ep = b.Eposta!.Trim().ToLowerInvariant();
        // Geçmişi olan kişi elle incelenir
        if (await db.Basvurular.AnyAsync(x => x.Id != b.Id && x.TcKimlikNo == b.TcKimlikNo && x.Durum != BasvuruDurumu.Bekliyor))
            return "bu T.C. ile önceden incelenmiş başvuru var";
        var tel = new string(b.Telefon.Where(char.IsDigit).ToArray());
        if (await db.Kullanicilar.AnyAsync(x => x.Eposta == ep)) return "bu e-postayla kayıtlı hesap var";
        var son10 = tel.Length >= 10 ? tel[^10..] : tel;
        if (son10.Length == 10 && (await db.Kullanicilar.Where(x => x.Telefon != null).Select(x => x.Telefon!).ToListAsync())
                .Any(t => { var r = new string(t.Where(char.IsDigit).ToArray()); return r.Length >= 10 && r[^10..] == son10; }))
            return "bu telefonla kayıtlı hesap var";
        // Aynı saatte aynı adresten seri başvuruya karşı: son 1 saatte 5'ten fazla otomatik onay varsa dur
        var saatOnce = DateTime.UtcNow.AddHours(-1);
        if (await db.Basvurular.CountAsync(x => x.IncelemeTarihi > saatOnce && x.InceleyenId == null && x.Durum == BasvuruDurumu.Onaylandi) >= 5)
            return "son bir saatte çok fazla otomatik onay oldu";
        return null;
    }

    /// <summary>Başvurudan saha personeli hesabı açar (kaydetmez). inceleyen null ise otomatik onaydır.</summary>
    private static async Task<(Kullanici K, string Gecici)> HesapAcAsync(AppDbContext db, GonulluBasvuru b, string? istenenAd, string? not, Guid? inceleyen)
    {
        var kadi = string.IsNullOrWhiteSpace(istenenAd) ? KullaniciAdiOner(b.AdSoyad) : istenenAd.Trim().ToLower();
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
        b.Durum = BasvuruDurumu.Onaylandi; b.IncelemeNotu = not; b.InceleyenId = inceleyen;
        b.IncelemeTarihi = DateTime.UtcNow; b.KullaniciId = k.Id;
        return (k, gecici);
    }

    /// <summary>Kurucu, başkan ve sekretere hem uygulama bildirimi hem e-posta.</summary>
    private static async Task YonetimeHaberVerAsync(AppDbContext db, EpostaServisi eposta, GonulluBasvuru b, Kullanici k, string site)
    {
        var yonetim = await db.Kullanicilar.Where(x => x.Aktif && (x.Rol == Rol.Admin || x.Rol == Rol.Baskan || x.Rol == Rol.Sekreter)).ToListAsync();
        foreach (var y in yonetim)
            db.Bildirimler.Add(new Bildirim { KullaniciId = y.Id, Tur = "Basvuru", Baslik = "Yeni gönüllü otomatik onaylandı", Metin = $"{b.AdSoyad} ({k.KullaniciAdi}) aramıza katıldı. Sakıncalı bulursanız panelden hesabı kapatabilirsiniz.", IlgiliId = b.Id });
        await db.SaveChangesAsync();
        var html = $"""
            <p><b>{WebUtility.HtmlEncode(b.AdSoyad)}</b> gönüllü başvurusu e-postası doğrulandığı için <b>otomatik onaylandı</b>.</p>
            <p style="color:#6E6466">Telefon: {WebUtility.HtmlEncode(b.Telefon)}<br>Yetenekler: {WebUtility.HtmlEncode(string.Join(", ", b.Yetenekler))}<br>Müsaitlik: {WebUtility.HtmlEncode(b.Musaitlik ?? "—")}<br>Kullanıcı adı: {WebUtility.HtmlEncode(k.KullaniciAdi)}</p>
            <p>Sakıncalı bulursanız <a href="{site}/panel/#/basvurular">şube panelinden</a> tek tuşla hesabı kapatabilirsiniz.</p>
            """;
        foreach (var y in yonetim.Where(x => KullaniciEndpoints.EpostaGecerli(x.Eposta)))
            await eposta.BilgiGonderAsync(y.Eposta!, $"Yeni gönüllü: {b.AdSoyad} (otomatik onay)", html);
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
