using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public class UyeIstegi
{
    public string AdSoyad { get; set; } = "";
    public string? UyeNo { get; set; }
    public string? Unvan { get; set; }
    public List<ToplantiTuru>? Kurullar { get; set; }
    public string? Telefon { get; set; }
    public string? Eposta { get; set; }
    public bool Aktif { get; set; } = true;
    /// <summary>Eski sürüm masaüstü yalnızca temel alanları gönderir; o durumda ayrıntılı alanlara dokunulmaz.</summary>
    public bool Ayrintili { get; set; }
    public string? TcKimlikNo { get; set; }
    public string? BabaAdi { get; set; }
    public string? AnaAdi { get; set; }
    public string? DogumYeri { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public string? Cinsiyet { get; set; }
    public string? MedeniHal { get; set; }
    public string? KanGrubu { get; set; }
    public string? NufusIl { get; set; }
    public string? NufusIlce { get; set; }
    public string? NufusMahalleKoy { get; set; }
    public string? CiltNo { get; set; }
    public string? AileSiraNo { get; set; }
    public string? SiraNo { get; set; }
    public string? Meslek { get; set; }
    public string? OgrenimDurumu { get; set; }
    public string? IsYeri { get; set; }
    public string? IkametAdresi { get; set; }
    public string? IsAdresi { get; set; }
    public string? TavsiyeEden1 { get; set; }
    public string? TavsiyeEden2 { get; set; }
    public bool EngelBeyani { get; set; }
    public bool KvkkOnay { get; set; }
    public DateOnly? BasvuruTarihi { get; set; }
    public DateOnly? KararTarihi { get; set; }
    public string? KararNo { get; set; }
    public DateOnly? AyrilmaTarihi { get; set; }
    public string? AyrilmaNedeni { get; set; }
    public string? Notlar { get; set; }
}
public record KatilimciIstegi(string AdSoyad, string? Unvan, Guid? UyeId, Guid? KullaniciId);
public record ToplantiIstegi(ToplantiTuru Tur, bool Olaganustu, string? SiraNo, DateTime Tarih, string Yer, List<string>? Gundem,
    string? Notlar, List<KatilimciIstegi>? Katilimcilar);
public record KatilimIstegi(Guid KatilimciId, bool? Katildi);

/// <summary>Üyeler, kurullar, toplantılar ve hazırun listeleri.</summary>
public static class ToplantiEndpoints
{
    public static readonly string[] TaramaTurleri = ["application/pdf", "image/jpeg", "image/png"];

    public static void Map(WebApplication app)
    {
        // ---------- Üyeler ----------
        var u = app.MapGroup("/api/uyeler").WithTags("Üyeler ve kurullar").RequireAuthorization("GorevYonetim");

        u.MapGet("/", async (string? ara, ToplantiTuru? kurul, bool? ayrilanlar, AppDbContext db) =>
        {
            var q = db.Uyeler.Where(x => ayrilanlar == true ? !x.Aktif : x.Aktif);
            if (!string.IsNullOrWhiteSpace(ara))
                q = q.Where(x => EF.Functions.ILike(x.AdSoyad, $"%{ara.Trim()}%") || (x.UyeNo != null && EF.Functions.ILike(x.UyeNo, $"%{ara.Trim()}%")));
            if (kurul is not null) { var k = kurul.Value.ToString(); q = q.Where(x => x.Kurullar.Contains(k)); }
            var liste = await q.OrderBy(x => x.AdSoyad).ToListAsync();
            // Listede T.C. kimlik numarası maskeli; tamamı yalnızca ayrıntıda (ve kayda geçerek) görülür
            return liste.Select(x => UyeOzet(x, maskeli: true));
        });

        u.MapGet("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Uyeler.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (x.TcKimlikNo is not null) { log.Ekle("Goruntuledi", "Uye", x.Id, $"{x.AdSoyad} üye kartı (T.C. dahil)"); await db.SaveChangesAsync(); }
            return Results.Ok(UyeOzet(x, maskeli: false));
        });

        u.MapPost("/{id:guid}/foto", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var x = await db.Uyeler.FindAsync([id], ct);
            if (x is null) return Results.NotFound();
            if (!MedyaDeposu.ProfilTurleri.Contains(dosya.ContentType)) return Results.Problem("Fotoğraf JPG, PNG veya WEBP olmalı.", statusCode: 415);
            if (dosya.Length is 0 or > MedyaDeposu.ProfilMaxBayt) return Results.Problem("Fotoğraf en fazla 5 MB olabilir.", statusCode: 413);
            x.FotoYolu = await depo.ProfilKaydetAsync(x.Id, dosya, x.FotoYolu, ct);
            log.Ekle("FotoGuncelledi", "Uye", x.Id, x.AdSoyad);
            await db.SaveChangesAsync(ct);
            return Results.Ok(UyeOzet(x, maskeli: false));
        }).DisableAntiforgery();

        u.MapGet("/{id:guid}/foto", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var x = await db.Uyeler.FindAsync(id);
            if (x?.FotoYolu is null) return Results.NotFound();
            var yol = depo.TamYol(x.FotoYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            var tur = Path.GetExtension(yol) switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
            return Results.File(yol, tur);
        });

        u.MapDelete("/{id:guid}/foto", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var x = await db.Uyeler.FindAsync(id);
            if (x is null) return Results.NotFound();
            depo.Sil(x.FotoYolu);
            x.FotoYolu = null;
            await db.SaveChangesAsync();
            return Results.Ok(UyeOzet(x, maskeli: false));
        });

        u.MapPost("/", async (UyeIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (UyeDogrula(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            var x = new Uye();
            Uygula(x, i);
            db.Uyeler.Add(x);
            log.Ekle("Olusturdu", "Uye", x.Id, x.AdSoyad);
            await db.SaveChangesAsync();
            return Results.Ok(UyeOzet(x, maskeli: false));
        });

        u.MapPut("/{id:guid}", async (Guid id, UyeIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Uyeler.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (UyeDogrula(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            Uygula(x, i);
            log.Ekle("Guncelledi", "Uye", x.Id, x.AdSoyad);
            await db.SaveChangesAsync();
            return Results.Ok(UyeOzet(x, maskeli: false));
        });

        // Toplantı türüne göre hazırun için önerilen katılımcılar
        u.MapGet("/hazirun-onerisi", async (ToplantiTuru tur, AppDbContext db) =>
        {
            if (tur == ToplantiTuru.Gonullu)
                return Results.Ok(await db.Kullanicilar.Where(k => k.Aktif && k.Rol == Rol.SahaPersoneli).OrderBy(k => k.AdSoyad)
                    .Select(k => new { AdSoyad = k.AdSoyad, Unvan = k.PersonelTipi == PersonelTipi.Gonullu ? "Gönüllü" : k.PersonelTipi == PersonelTipi.DisPersonel ? "Dış personel" : "Personel", UyeId = (Guid?)null, KullaniciId = (Guid?)k.Id })
                    .ToListAsync());
            var t = tur.ToString();
            return Results.Ok(await db.Uyeler.Where(x => x.Aktif && x.Kurullar.Contains(t)).OrderBy(x => x.AdSoyad)
                .Select(x => new { x.AdSoyad, x.Unvan, UyeId = (Guid?)x.Id, KullaniciId = (Guid?)null }).ToListAsync());
        });

        // ---------- Toplantılar ----------
        var g = app.MapGroup("/api/toplantilar").WithTags("Toplantılar ve hazırun").RequireAuthorization("GorevYonetim");

        g.MapGet("/", async (ToplantiTuru? tur, AppDbContext db) =>
        {
            var q = db.Toplantilar.AsQueryable();
            if (tur is not null) q = q.Where(x => x.Tur == tur);
            return await q.OrderByDescending(x => x.Tarih).Take(200).Select(x => new
            {
                x.Id, x.Tur, x.Olaganustu, x.SiraNo, x.Tarih, x.Yer,
                KatilimciSayisi = x.Katilimcilar.Count,
                KatilanSayisi = x.Katilimcilar.Count(k => k.Katildi == true),
                TaramaVar = x.TaramaYolu != null,
            }).ToListAsync();
        });

        g.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
        {
            var t = await db.Toplantilar.Include(x => x.Katilimcilar).FirstOrDefaultAsync(x => x.Id == id);
            if (t is null) return Results.NotFound();
            t.Katilimcilar = t.Katilimcilar.OrderBy(k => k.Sira).ToList();
            return Results.Ok(new { toplanti = t, taramaVar = t.TaramaYolu != null });
        });

        g.MapPost("/", async (ToplantiIstegi i, HttpContext ctx, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Yer)) return Results.Problem("Toplantı yerini yazın.", statusCode: 400);
            var t = new Toplanti { OlusturanId = ctx.User.Id() };
            Uygula(t, i);
            t.SiraNo = string.IsNullOrWhiteSpace(i.SiraNo) ? await SiraOnerAsync(db, i.Tur, t.Tarih) : i.SiraNo.Trim();
            t.Katilimcilar = (i.Katilimcilar ?? new()).Where(k => !string.IsNullOrWhiteSpace(k.AdSoyad))
                .Select((k, n) => new ToplantiKatilimci { Sira = n + 1, AdSoyad = k.AdSoyad.Trim(), Unvan = k.Unvan, UyeId = k.UyeId, KullaniciId = k.KullaniciId })
                .ToList();
            db.Toplantilar.Add(t);
            log.Ekle("Olusturdu", "Toplanti", t.Id, $"{t.Tur} {t.SiraNo}");
            await db.SaveChangesAsync();
            return Results.Ok(new { t.Id, t.SiraNo });
        });

        g.MapPut("/{id:guid}", async (Guid id, ToplantiIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var t = await db.Toplantilar.Include(x => x.Katilimcilar).FirstOrDefaultAsync(x => x.Id == id);
            if (t is null) return Results.NotFound();
            Uygula(t, i);
            if (!string.IsNullOrWhiteSpace(i.SiraNo)) t.SiraNo = i.SiraNo.Trim();
            if (i.Katilimcilar is not null)
            {
                db.ToplantiKatilimcilari.RemoveRange(t.Katilimcilar);
                t.Katilimcilar = i.Katilimcilar.Where(k => !string.IsNullOrWhiteSpace(k.AdSoyad))
                    .Select((k, n) => new ToplantiKatilimci { ToplantiId = t.Id, Sira = n + 1, AdSoyad = k.AdSoyad.Trim(), Unvan = k.Unvan, UyeId = k.UyeId, KullaniciId = k.KullaniciId })
                    .ToList();
            }
            log.Ekle("Guncelledi", "Toplanti", t.Id);
            await db.SaveChangesAsync();
            return Results.Ok(new { t.Id, t.SiraNo });
        });

        // Toplantıdan sonra kimin katıldığını işaretle
        g.MapPost("/{id:guid}/katilim", async (Guid id, List<KatilimIstegi> liste, AppDbContext db, IslemKaydedici log) =>
        {
            var katilimcilar = await db.ToplantiKatilimcilari.Where(k => k.ToplantiId == id).ToListAsync();
            if (katilimcilar.Count == 0 && !await db.Toplantilar.AnyAsync(x => x.Id == id)) return Results.NotFound();
            foreach (var i in liste)
                if (katilimcilar.FirstOrDefault(x => x.Id == i.KatilimciId) is { } kat) kat.Katildi = i.Katildi;
            log.Ekle("KatilimKaydetti", "Toplanti", id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Islak imzalı hazırunun taraması (PDF / JPG / PNG)
        g.MapPost("/{id:guid}/tarama", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var t = await db.Toplantilar.FindAsync([id], ct);
            if (t is null) return Results.NotFound();
            if (!TaramaTurleri.Contains(dosya.ContentType)) return Results.Problem("PDF, JPG veya PNG yükleyin.", statusCode: 415);
            if (dosya.Length is 0 or > 25 * 1024 * 1024) return Results.Problem("Dosya en fazla 25 MB olabilir.", statusCode: 413);
            t.TaramaYolu = await depo.KaydetAsync(id, dosya, ct);
            t.TaramaTipi = dosya.ContentType;
            log.Ekle("TaramaEkledi", "Toplanti", id);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).DisableAntiforgery();

        g.MapGet("/{id:guid}/tarama", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var t = await db.Toplantilar.FindAsync(id);
            if (t?.TaramaYolu is null) return Results.NotFound();
            var yol = depo.TamYol(t.TaramaYolu);
            return File.Exists(yol) ? Results.File(yol, t.TaramaTipi ?? "application/octet-stream", $"hazirun-{t.SiraNo.Replace('/', '-')}{Path.GetExtension(yol)}") : Results.NotFound();
        });
    }

    private static string? B(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string? UyeDogrula(UyeIstegi i)
    {
        if (string.IsNullOrWhiteSpace(i.AdSoyad)) return "Ad soyad yazın.";
        if (i.Ayrintili && !string.IsNullOrWhiteSpace(i.TcKimlikNo) && !TcKimlik.Gecerli(i.TcKimlikNo.Trim())) return "T.C. kimlik numarası geçersiz.";
        return null;
    }

    private static void Uygula(Uye x, UyeIstegi i)
    {
        x.AdSoyad = i.AdSoyad.Trim(); x.UyeNo = B(i.UyeNo); x.Unvan = B(i.Unvan);
        x.Kurullar = (i.Kurullar ?? new()).Distinct().Select(k => k.ToString()).ToList();
        x.Telefon = B(i.Telefon); x.Eposta = B(i.Eposta); x.Aktif = i.Aktif;
        if (!i.Ayrintili) return;
        x.TcKimlikNo = B(i.TcKimlikNo); x.BabaAdi = B(i.BabaAdi); x.AnaAdi = B(i.AnaAdi); x.DogumYeri = B(i.DogumYeri);
        x.DogumTarihi = i.DogumTarihi; x.Cinsiyet = B(i.Cinsiyet); x.MedeniHal = B(i.MedeniHal); x.KanGrubu = B(i.KanGrubu);
        x.NufusIl = B(i.NufusIl); x.NufusIlce = B(i.NufusIlce); x.NufusMahalleKoy = B(i.NufusMahalleKoy);
        x.CiltNo = B(i.CiltNo); x.AileSiraNo = B(i.AileSiraNo); x.SiraNo = B(i.SiraNo);
        x.Meslek = B(i.Meslek); x.OgrenimDurumu = B(i.OgrenimDurumu); x.IsYeri = B(i.IsYeri);
        x.IkametAdresi = B(i.IkametAdresi); x.IsAdresi = B(i.IsAdresi);
        x.TavsiyeEden1 = B(i.TavsiyeEden1); x.TavsiyeEden2 = B(i.TavsiyeEden2);
        x.EngelBeyani = i.EngelBeyani; x.KvkkOnay = i.KvkkOnay;
        x.BasvuruTarihi = i.BasvuruTarihi; x.KararTarihi = i.KararTarihi; x.KararNo = B(i.KararNo);
        x.AyrilmaTarihi = i.AyrilmaTarihi; x.AyrilmaNedeni = B(i.AyrilmaNedeni); x.Notlar = B(i.Notlar);
        if (x.AyrilmaTarihi is not null) x.Aktif = false;
    }

    private static object UyeOzet(Uye x, bool maskeli) => new
    {
        x.Id, x.AdSoyad, x.UyeNo, x.Unvan, x.Kurullar, x.Telefon, x.Eposta, x.Aktif, x.OlusturmaTarihi,
        TcKimlikNo = maskeli && x.TcKimlikNo is not null ? TcKimlik.Maskele(x.TcKimlikNo) : x.TcKimlikNo,
        x.BabaAdi, x.AnaAdi, x.DogumYeri, x.DogumTarihi, x.Cinsiyet, x.MedeniHal, x.KanGrubu,
        x.NufusIl, x.NufusIlce, x.NufusMahalleKoy, x.CiltNo, x.AileSiraNo, x.SiraNo,
        x.Meslek, x.OgrenimDurumu, x.IsYeri, x.IkametAdresi, x.IsAdresi, x.TavsiyeEden1, x.TavsiyeEden2,
        x.EngelBeyani, x.KvkkOnay, x.BasvuruTarihi, x.KararTarihi, x.KararNo, x.AyrilmaTarihi, x.AyrilmaNedeni, x.Notlar,
        FotoVar = x.FotoYolu != null,
    };

    private static void Uygula(Toplanti t, ToplantiIstegi i)
    {
        t.Tur = i.Tur; t.Olaganustu = i.Olaganustu; t.Tarih = i.Tarih.ToUniversalTime(); t.Yer = i.Yer.Trim();
        t.Gundem = (i.Gundem ?? new()).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        t.Notlar = i.Notlar;
    }

    /// <summary>Aynı türdeki toplantılar için yıl içinde sıra: 2026/1, 2026/2…</summary>
    private static async Task<string> SiraOnerAsync(AppDbContext db, ToplantiTuru tur, DateTime tarih)
    {
        var yil = tarih.ToUniversalTime().Year;
        var bas = new DateTime(yil, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var adet = await db.Toplantilar.CountAsync(x => x.Tur == tur && x.Tarih >= bas && x.Tarih < bas.AddYears(1));
        return $"{yil}/{adet + 1}";
    }
}
