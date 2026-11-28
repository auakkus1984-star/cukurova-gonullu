using System.Globalization;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record YaziOlusturIstegi(YaziTuru Tur, string Muhatap, string? EtkinlikAdi, DateOnly? Baslangic, DateOnly? Bitis,
    string? Saat, string? Yer, string? Aciklama, string? Ekler, string? ImzaAdSoyad, string? ImzaUnvan);
public record YaziGuncelleIstegi(string Muhatap, string Konu, string Metin, string? Ekler, string ImzaAdSoyad, string ImzaUnvan,
    YaziDurumu Durum, string? Notlar, DateTime? YaziTarihi);
public record OzelGunIstegi(string Ad, int Ay, int Gun, int SureGun, int? Yil, int KacGunOnce, string Muhatap, string Etkinlik, string? Yer, bool Aktif = true);

/// <summary>Valilik / kaymakamlık izin yazıları ve özel gün takvimi.</summary>
public static class YaziEndpoints
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/yazilar").WithTags("Resmî yazılar").RequireAuthorization("GorevYonetim");

        g.MapGet("/", async (YaziDurumu? durum, int? yil, AppDbContext db) =>
        {
            var q = db.ResmiYazilar.AsQueryable();
            if (durum is not null) q = q.Where(x => x.Durum == durum);
            if (yil is not null) q = q.Where(x => x.Yil == yil);
            var liste = await q.OrderByDescending(x => x.Yil).ThenByDescending(x => x.Sira).Take(300).ToListAsync();
            return liste.Select(Ozet);
        });

        g.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
            await db.ResmiYazilar.FindAsync(id) is { } y ? Results.Ok(Detay(y)) : Results.NotFound());

        g.MapPost("/", async (YaziOlusturIstegi i, HttpContext ctx, AppDbContext db, IConfiguration cfg, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Muhatap)) return Results.Problem("Muhatap kurumu yazın.", statusCode: 400);
            var y = new ResmiYazi
            {
                Tur = i.Tur, Muhatap = MuhatapDuzelt(i.Muhatap), EtkinlikBaslangic = i.Baslangic, EtkinlikBitis = i.Bitis ?? i.Baslangic,
                Saat = i.Saat?.Trim(), Yer = i.Yer?.Trim(), Ekler = i.Ekler?.Trim(), OlusturanId = ctx.User.Id(),
                ImzaAdSoyad = string.IsNullOrWhiteSpace(i.ImzaAdSoyad) ? Baskan(cfg) : i.ImzaAdSoyad.Trim(),
                ImzaUnvan = string.IsNullOrWhiteSpace(i.ImzaUnvan) ? "Şube Başkanı" : i.ImzaUnvan.Trim(),
            };
            (y.Konu, y.Metin) = Sablon.Olustur(i.Tur, i.EtkinlikAdi, y.EtkinlikBaslangic, y.EtkinlikBitis, y.Saat, y.Yer, i.Aciklama);
            await NumaraVerAsync(db, y);
            log.Ekle("Olusturdu", "ResmiYazi", y.Id, y.SayiNo);
            await db.SaveChangesAsync();
            return Results.Ok(Detay(y));
        });

        g.MapPut("/{id:guid}", async (Guid id, YaziGuncelleIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var y = await db.ResmiYazilar.FindAsync(id);
            if (y is null) return Results.NotFound();
            y.Muhatap = MuhatapDuzelt(i.Muhatap); y.Konu = i.Konu.Trim(); y.Metin = i.Metin.Trim(); y.Ekler = i.Ekler?.Trim();
            y.ImzaAdSoyad = i.ImzaAdSoyad.Trim(); y.ImzaUnvan = i.ImzaUnvan.Trim(); y.Notlar = i.Notlar;
            if (i.YaziTarihi is not null) y.YaziTarihi = i.YaziTarihi.Value.ToUniversalTime();
            if (y.Durum != i.Durum) log.Ekle("DurumDegisti", "ResmiYazi", y.Id, $"{y.Durum} → {i.Durum}");
            y.Durum = i.Durum;
            await db.SaveChangesAsync();
            return Results.Ok(Detay(y));
        });

        g.MapPost("/{id:guid}/tarama", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var y = await db.ResmiYazilar.FindAsync([id], ct);
            if (y is null) return Results.NotFound();
            if (!ToplantiEndpoints.TaramaTurleri.Contains(dosya.ContentType)) return Results.Problem("PDF, JPG veya PNG yükleyin.", statusCode: 415);
            if (dosya.Length is 0 or > 25 * 1024 * 1024) return Results.Problem("Dosya en fazla 25 MB olabilir.", statusCode: 413);
            y.TaramaYolu = await depo.KaydetAsync(id, dosya, ct);
            y.TaramaTipi = dosya.ContentType;
            if (y.Durum is YaziDurumu.Taslak or YaziDurumu.ImzaBekliyor) y.Durum = YaziDurumu.Gonderildi;
            log.Ekle("TaramaEkledi", "ResmiYazi", id);
            await db.SaveChangesAsync(ct);
            return Results.Ok(Detay(y));
        }).DisableAntiforgery();

        g.MapGet("/{id:guid}/tarama", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var y = await db.ResmiYazilar.FindAsync(id);
            if (y?.TaramaYolu is null) return Results.NotFound();
            var yol = depo.TamYol(y.TaramaYolu);
            return File.Exists(yol) ? Results.File(yol, y.TaramaTipi ?? "application/octet-stream", $"{y.SayiNo.Replace('/', '-')}{Path.GetExtension(yol)}") : Results.NotFound();
        });

        // ---------- Özel günler ----------
        var o = app.MapGroup("/api/ozel-gunler").WithTags("Özel günler").RequireAuthorization("GorevYonetim");

        o.MapGet("/", async (AppDbContext db) =>
        {
            var bugun = Turkiye.Bugun();
            var liste = await db.OzelGunler.Where(x => x.Aktif).ToListAsync();
            return liste.Select(x => new { gun = x, siradaki = SiradakiTarih(x, bugun) })
                .OrderBy(x => x.siradaki ?? DateOnly.MaxValue).ToList();
        });

        o.MapPost("/", async (OzelGunIstegi i, AppDbContext db) =>
        {
            var x = new OzelGun();
            if (Uygula(x, i) is { } hata) return Results.Problem(hata, statusCode: 400);
            db.OzelGunler.Add(x);
            await db.SaveChangesAsync();
            return Results.Ok(x);
        });

        o.MapPut("/{id:guid}", async (Guid id, OzelGunIstegi i, AppDbContext db) =>
        {
            var x = await db.OzelGunler.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (Uygula(x, i) is { } hata) return Results.Problem(hata, statusCode: 400);
            await db.SaveChangesAsync();
            return Results.Ok(x);
        });
    }

    // ---------- Yardımcılar ----------
    public static object Ozet(ResmiYazi y) => new
    {
        y.Id, y.SayiNo, y.Tur, y.Muhatap, y.Konu, y.Durum, y.EtkinlikBaslangic, y.EtkinlikBitis, y.YaziTarihi,
        y.OtomatikHazirlandi, TaramaVar = y.TaramaYolu != null
    };

    public static object Detay(ResmiYazi y) => new
    {
        y.Id, y.SayiNo, y.Tur, y.Muhatap, y.Konu, y.Metin, y.Ekler, y.EtkinlikBaslangic, y.EtkinlikBitis, y.Saat, y.Yer,
        y.ImzaAdSoyad, y.ImzaUnvan, y.Durum, y.OzelGunId, y.OtomatikHazirlandi, y.Notlar, y.YaziTarihi, y.OlusturmaTarihi,
        TaramaVar = y.TaramaYolu != null, y.TaramaTipi
    };

    public static string Baskan(IConfiguration cfg) => cfg["Sube:BaskanAdSoyad"] is { Length: > 0 } b ? b : "[ŞUBE BAŞKANI AD SOYAD]";

    private static string MuhatapDuzelt(string m) => m.Trim().ToUpper(Tr);

    /// <summary>Yıl içinde sıra numarası verir: ÇKR-2026/0001</summary>
    public static async Task NumaraVerAsync(AppDbContext db, ResmiYazi y)
    {
        y.Yil = Turkiye.Bugun().Year;
        y.Sira = (await db.ResmiYazilar.Where(x => x.Yil == y.Yil).MaxAsync(x => (int?)x.Sira) ?? 0) + 1;
        db.ResmiYazilar.Add(y);
    }

    /// <summary>Özel günün bugünden itibaren ilk tarihi (bitmemiş olanı).</summary>
    public static DateOnly? SiradakiTarih(OzelGun x, DateOnly bugun)
    {
        foreach (var yil in x.Yil is int sabit ? new[] { sabit } : new[] { bugun.Year, bugun.Year + 1 })
        {
            if (x.Gun > DateTime.DaysInMonth(yil, x.Ay)) continue;
            var t = new DateOnly(yil, x.Ay, x.Gun);
            if (t.AddDays(Math.Max(1, x.SureGun) - 1) >= bugun) return t;
        }
        return null;
    }

    private static string? Uygula(OzelGun x, OzelGunIstegi i)
    {
        if (string.IsNullOrWhiteSpace(i.Ad)) return "Özel günün adını yazın.";
        if (i.Ay is < 1 or > 12 || i.Gun is < 1 or > 31) return "Tarih geçersiz.";
        x.Ad = i.Ad.Trim(); x.Ay = i.Ay; x.Gun = i.Gun; x.SureGun = Math.Clamp(i.SureGun, 1, 31); x.Yil = i.Yil;
        x.KacGunOnce = Math.Clamp(i.KacGunOnce, 3, 90); x.Muhatap = MuhatapDuzelt(i.Muhatap); x.Etkinlik = i.Etkinlik.Trim();
        x.Yer = i.Yer?.Trim(); x.Aktif = i.Aktif;
        return null;
    }
}

/// <summary>Resmî yazı metin şablonları.</summary>
public static class Sablon
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static string Aralik(DateOnly? bas, DateOnly? bit)
    {
        if (bas is null) return "[TARİH]";
        if (bit is null || bit == bas) return $"{bas:dd.MM.yyyy} tarihinde";
        return $"{bas:dd.MM.yyyy} - {bit:dd.MM.yyyy} tarihleri arasında";
    }

    public static (string Konu, string Metin) Olustur(YaziTuru tur, string? etkinlikAdi, DateOnly? bas, DateOnly? bit,
        string? saat, string? yer, string? aciklama)
    {
        var tarih = Aralik(bas, bit);
        var saatMetni = string.IsNullOrWhiteSpace(saat) ? "" : $", saat {saat} arasında";
        var yerMetni = string.IsNullOrWhiteSpace(yer) ? "[ETKİNLİK YERİ]" : yer.Trim();
        var ek = string.IsNullOrWhiteSpace(aciklama) ? "" : " " + aciklama.Trim().TrimEnd('.') + ".";
        const string giris = "Türk Kızılay Adana Çukurova Şubesi olarak";
        const string kapanis = "\n\nGereğini bilgilerinize arz ederim.";

        return tur switch
        {
            YaziTuru.Stant => ("Stant / kermes açma izni hk.",
                $"{giris} {tarih}{saatMetni} {yerMetni} adresinde, Türk Kızılay'ın tanıtımı, gönüllü kazanımı ve bağış faaliyetleri kapsamında stant / kermes açılması planlanmaktadır.{ek}\n\n" +
                "Söz konusu faaliyetin belirtilen tarih ve yerde yapılabilmesi için gerekli iznin verilmesi hususunda;" + kapanis),

            YaziTuru.KanKampanyasi => ("Kan bağışı kampanyası izni hk.",
                $"{giris} {tarih}{saatMetni} {yerMetni} adresinde, Türk Kızılay kan bağışı aracının konumlandırılarak kan bağışı kampanyası düzenlenmesi planlanmaktadır.{ek}\n\n" +
                "Kampanya süresince kan bağışı aracının ve stant alanının belirtilen yerde konuşlandırılabilmesi için gerekli iznin verilmesi hususunda;" + kapanis),

            YaziTuru.OzelGun => ($"{(string.IsNullOrWhiteSpace(etkinlikAdi) ? "Özel gün" : etkinlikAdi.Trim())} etkinliği izni hk.",
                $"{(string.IsNullOrWhiteSpace(etkinlikAdi) ? "[ÖZEL GÜN]" : etkinlikAdi.Trim())} münasebetiyle, {giris} {tarih}{saatMetni} {yerMetni} adresinde " +
                $"{(string.IsNullOrWhiteSpace(aciklama) ? "stant açılması ve tanıtım / kan bağışı etkinliği düzenlenmesi" : aciklama.Trim().TrimEnd('.'))} planlanmaktadır.\n\n" +
                "Söz konusu etkinliğin belirtilen tarih ve yerde yapılabilmesi için gerekli iznin verilmesi hususunda;" + kapanis),

            YaziTuru.YardimDagitim => ("Yardım dağıtımı / bağış toplama faaliyeti hk.",
                $"{giris} {tarih}{saatMetni} {yerMetni} adresinde, ihtiyaç sahibi vatandaşlarımıza yönelik yardım dağıtımı ve bağış toplama faaliyeti yapılması planlanmaktadır.{ek}\n\n" +
                "Faaliyet süresince gerekli tedbirlerin alınması ve izin verilmesi hususunda;" + kapanis),

            _ => (string.IsNullOrWhiteSpace(etkinlikAdi) ? "[KONU] hk." : etkinlikAdi.Trim() + " hk.",
                $"{giris} {aciklama?.Trim() ?? "[METİN]"}" + kapanis),
        };
    }
}

/// <summary>Her gün yaklaşan özel günlere bakar; zamanı gelenler için izin yazısı taslağını kendiliğinden hazırlar.</summary>
public class OzelGunTaslakServisi(IServiceProvider sp, ILogger<OzelGunTaslakServisi> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), ct); // açılışta veritabanının hazır olmasını bekle
        while (!ct.IsCancellationRequested)
        {
            try { await CalistirAsync(ct); }
            catch (Exception ex) { log.LogWarning(ex, "Özel gün taslakları hazırlanamadı"); }
            await Task.Delay(TimeSpan.FromHours(6), ct);
        }
    }

    private async Task CalistirAsync(CancellationToken ct)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var bugun = Turkiye.Bugun();

        foreach (var og in await db.OzelGunler.Where(x => x.Aktif).ToListAsync(ct))
        {
            if (YaziEndpoints.SiradakiTarih(og, bugun) is not DateOnly tarih) continue;
            if (tarih.DayNumber - bugun.DayNumber > og.KacGunOnce) continue;
            if (await db.ResmiYazilar.AnyAsync(y => y.OzelGunId == og.Id && y.EtkinlikBaslangic == tarih, ct)) continue;

            var bitis = tarih.AddDays(Math.Max(1, og.SureGun) - 1);
            var y = new ResmiYazi
            {
                Tur = YaziTuru.OzelGun, Muhatap = og.Muhatap, EtkinlikBaslangic = tarih, EtkinlikBitis = bitis, Yer = og.Yer,
                OzelGunId = og.Id, OtomatikHazirlandi = true, ImzaAdSoyad = YaziEndpoints.Baskan(cfg), ImzaUnvan = "Şube Başkanı",
                Notlar = $"{og.Ad} için {og.KacGunOnce} gün önceden otomatik hazırlandı. Yer ve saati kontrol edip yazdırın.",
            };
            (y.Konu, y.Metin) = Sablon.Olustur(YaziTuru.OzelGun, og.Ad, tarih, bitis, null, og.Yer, og.Etkinlik);
            await YaziEndpoints.NumaraVerAsync(db, y);
            await db.SaveChangesAsync(ct);
            log.LogInformation("{Ad} için izin yazısı taslağı hazırlandı: {Sayi}", og.Ad, y.SayiNo);
        }
    }
}
