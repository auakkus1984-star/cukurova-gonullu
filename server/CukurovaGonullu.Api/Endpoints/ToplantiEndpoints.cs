using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record UyeIstegi(string AdSoyad, string? UyeNo, string? Unvan, List<ToplantiTuru>? Kurullar, string? Telefon, string? Eposta, bool Aktif = true);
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

        u.MapGet("/", async (string? ara, ToplantiTuru? kurul, AppDbContext db) =>
        {
            var q = db.Uyeler.Where(x => x.Aktif);
            if (!string.IsNullOrWhiteSpace(ara)) q = q.Where(x => EF.Functions.ILike(x.AdSoyad, $"%{ara.Trim()}%"));
            if (kurul is not null) { var k = kurul.Value.ToString(); q = q.Where(x => x.Kurullar.Contains(k)); }
            return await q.OrderBy(x => x.AdSoyad).ToListAsync();
        });

        u.MapPost("/", async (UyeIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.AdSoyad)) return Results.Problem("Ad soyad yazın.", statusCode: 400);
            var x = new Uye();
            Uygula(x, i);
            db.Uyeler.Add(x);
            log.Ekle("Olusturdu", "Uye", x.Id, x.AdSoyad);
            await db.SaveChangesAsync();
            return Results.Ok(x);
        });

        u.MapPut("/{id:guid}", async (Guid id, UyeIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var x = await db.Uyeler.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.AdSoyad)) return Results.Problem("Ad soyad yazın.", statusCode: 400);
            Uygula(x, i);
            log.Ekle("Guncelledi", "Uye", x.Id);
            await db.SaveChangesAsync();
            return Results.Ok(x);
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

    private static void Uygula(Uye x, UyeIstegi i)
    {
        x.AdSoyad = i.AdSoyad.Trim(); x.UyeNo = i.UyeNo?.Trim(); x.Unvan = i.Unvan?.Trim();
        x.Kurullar = (i.Kurullar ?? new()).Distinct().Select(k => k.ToString()).ToList();
        x.Telefon = i.Telefon?.Trim(); x.Eposta = i.Eposta?.Trim(); x.Aktif = i.Aktif;
    }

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
