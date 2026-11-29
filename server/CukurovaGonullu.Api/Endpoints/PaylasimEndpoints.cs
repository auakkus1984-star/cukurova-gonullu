using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record PaylasimIstegi(string Baslik, string? Metin, DateOnly Tarih, string? Yer, string? YoutubeAdresi, bool Yayinda);

/// <summary>Vitrinde "Faaliyetlerimizden": kermes, ziyaret, resmî buluşma paylaşımları. Ay Yazılım</summary>
public static class PaylasimEndpoints
{
    private const long FotoMax = 10 * 1024 * 1024, VideoMax = 60 * 1024 * 1024;
    private static readonly string[] FotoTurleri = ["image/jpeg", "image/png", "image/webp"];
    private static readonly string[] VideoTurleri = ["video/mp4", "video/webm", "video/quicktime"];

    private static object Ozet(Paylasim p, bool yonetim) => new
    {
        p.Id, p.Baslik, p.Metin, p.Tarih, p.Yer, p.YoutubeAdresi, Youtube = YoutubeKimligi(p.YoutubeAdresi),
        p.Yayinda, p.YayinTarihi, OlusturmaTarihi = yonetim ? p.OlusturmaTarihi : (DateTime?)null,
        Medyalar = p.Medyalar.OrderBy(m => m.Sira).ThenBy(m => m.YuklemeTarihi)
            .Select(m => new { m.Id, m.Tip, m.IcerikTipi, m.Boyut, Adres = $"/api/paylasimlar/medya/{m.Id}" }),
    };

    /// <summary>youtube.com/watch?v=…, youtu.be/…, /shorts/… adreslerinden 11 haneli video kimliği.</summary>
    public static string? YoutubeKimligi(string? adres)
    {
        if (string.IsNullOrWhiteSpace(adres)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(adres, @"(?:youtu\.be/|v=|/shorts/|/embed/|/live/)([A-Za-z0-9_-]{11})");
        return m.Success ? m.Groups[1].Value : null;
    }

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/paylasimlar").WithTags("Faaliyet paylaşımları");

        // Herkese açık akış (yalnızca yayındakiler)
        g.MapGet("/", async (int? sayfa, AppDbContext db) =>
        {
            var s = Math.Max(1, sayfa ?? 1);
            var l = await db.Paylasimlar.Include(x => x.Medyalar).Where(x => x.Yayinda)
                .OrderByDescending(x => x.Tarih).ThenByDescending(x => x.OlusturmaTarihi).Skip((s - 1) * 12).Take(12).ToListAsync();
            return Results.Ok(l.Select(p => Ozet(p, false)));
        }).AllowAnonymous().RequireRateLimiting("vitrin");

        g.MapGet("/medya/{id:guid}", async (Guid id, HttpContext h, AppDbContext db, MedyaDeposu depo) =>
        {
            var m = await db.PaylasimMedyalari.FindAsync(id);
            if (m is null) return Results.NotFound();
            var p = await db.Paylasimlar.FindAsync(m.PaylasimId);
            if (p is null || (!p.Yayinda && !(h.User.Identity?.IsAuthenticated == true && h.User.OfisRoluMu()))) return Results.NotFound();
            var yol = depo.TamYol(m.DosyaYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            h.Response.Headers.CacheControl = p.Yayinda ? "public, max-age=86400" : "private, no-store";
            return Results.File(yol, m.IcerikTipi, enableRangeProcessing: true);
        }).AllowAnonymous();

        // ---- Yönetim (başkan, sekreter, kurucu) ----
        g.MapGet("/tum", async (AppDbContext db) =>
        {
            var l = await db.Paylasimlar.Include(x => x.Medyalar).OrderByDescending(x => x.Tarih).ThenByDescending(x => x.OlusturmaTarihi).Take(300).ToListAsync();
            return l.Select(p => Ozet(p, true));
        }).RequireAuthorization("GorevYonetim");

        g.MapPost("/", async (PaylasimIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (Hata(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            var p = new Paylasim { OlusturanId = h.User.Id() };
            Uygula(p, i);
            db.Paylasimlar.Add(p);
            log.Ekle("Olusturdu", "Paylasim", p.Id, p.Baslik);
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(p, true));
        }).RequireAuthorization("GorevYonetim");

        g.MapPut("/{id:guid}", async (Guid id, PaylasimIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var p = await db.Paylasimlar.Include(x => x.Medyalar).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            if (Hata(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            Uygula(p, i);
            log.Ekle("Guncelledi", "Paylasim", p.Id, p.Yayinda ? "yayında" : "taslak");
            await db.SaveChangesAsync();
            return Results.Ok(Ozet(p, true));
        }).RequireAuthorization("GorevYonetim");

        g.MapDelete("/{id:guid}", async (Guid id, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var p = await db.Paylasimlar.Include(x => x.Medyalar).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            foreach (var m in p.Medyalar) depo.Sil(m.DosyaYolu);
            db.Paylasimlar.Remove(p);
            log.Ekle("Sildi", "Paylasim", id, p.Baslik);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        g.MapPost("/{id:guid}/medya", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var p = await db.Paylasimlar.Include(x => x.Medyalar).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (p is null) return Results.NotFound();
            var video = VideoTurleri.Contains(dosya.ContentType);
            if (!video && !FotoTurleri.Contains(dosya.ContentType))
                return Results.Problem("Yalnızca fotoğraf (JPG, PNG, WEBP) veya video (MP4, MOV, WEBM) yüklenebilir.", statusCode: 400);
            if (dosya.Length > (video ? VideoMax : FotoMax))
                return Results.Problem(video ? "Video en fazla 60 MB olabilir. Uzun videolar için YouTube adresi ekleyin." : "Fotoğraf en fazla 10 MB olabilir.", statusCode: 400);
            if (p.Medyalar.Count >= 20) return Results.Problem("Bir paylaşıma en fazla 20 dosya eklenebilir.", statusCode: 400);
            if (video && p.Medyalar.Count(m => m.Tip == MedyaTipi.Video) >= 3) return Results.Problem("Bir paylaşıma en fazla 3 video eklenebilir.", statusCode: 400);
            var yol = await depo.KaydetAsync(id, dosya, ct);
            var m = new PaylasimMedya
            {
                PaylasimId = id, Tip = video ? MedyaTipi.Video : MedyaTipi.Foto, DosyaYolu = yol,
                IcerikTipi = dosya.ContentType, Boyut = dosya.Length, Sira = p.Medyalar.Count,
            };
            db.PaylasimMedyalari.Add(m);
            log.Ekle("MedyaEkledi", "Paylasim", id, dosya.ContentType);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { m.Id, m.Tip, Adres = $"/api/paylasimlar/medya/{m.Id}" });
        }).RequireAuthorization("GorevYonetim").DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(80 * 1024 * 1024));

        g.MapDelete("/medya/{id:guid}", async (Guid id, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var m = await db.PaylasimMedyalari.FindAsync(id);
            if (m is null) return Results.NotFound();
            depo.Sil(m.DosyaYolu);
            db.PaylasimMedyalari.Remove(m);
            log.Ekle("MedyaSildi", "Paylasim", m.PaylasimId);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");

        // Kapak fotoğrafı: seçilen medyayı başa al
        g.MapPost("/medya/{id:guid}/kapak", async (Guid id, AppDbContext db) =>
        {
            var m = await db.PaylasimMedyalari.FindAsync(id);
            if (m is null) return Results.NotFound();
            var l = await db.PaylasimMedyalari.Where(x => x.PaylasimId == m.PaylasimId).OrderBy(x => x.Sira).ThenBy(x => x.YuklemeTarihi).ToListAsync();
            var n = 1;
            foreach (var x in l) x.Sira = x.Id == id ? 0 : n++;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("GorevYonetim");
    }

    private static string? Hata(PaylasimIstegi i)
    {
        if (string.IsNullOrWhiteSpace(i.Baslik) || i.Baslik.Trim().Length < 3) return "Başlık yazın.";
        if (i.Baslik.Length > 150) return "Başlık en fazla 150 karakter olabilir.";
        if ((i.Metin?.Length ?? 0) > 2000) return "Not en fazla 2000 karakter olabilir.";
        if (!string.IsNullOrWhiteSpace(i.YoutubeAdresi) && YoutubeKimligi(i.YoutubeAdresi) is null) return "YouTube adresi tanınamadı.";
        return null;
    }

    private static void Uygula(Paylasim p, PaylasimIstegi i)
    {
        p.Baslik = i.Baslik.Trim(); p.Metin = i.Metin?.Trim(); p.Tarih = i.Tarih; p.Yer = i.Yer?.Trim();
        p.YoutubeAdresi = string.IsNullOrWhiteSpace(i.YoutubeAdresi) ? null : i.YoutubeAdresi.Trim();
        if (i.Yayinda && !p.Yayinda) p.YayinTarihi = DateTime.UtcNow;
        p.Yayinda = i.Yayinda;
    }
}
