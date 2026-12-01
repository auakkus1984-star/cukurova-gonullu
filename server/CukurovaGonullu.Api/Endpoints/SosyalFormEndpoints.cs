using System.Text.Json;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record SosyalFormIstegi(Guid HaneId, string Tur, DateOnly Tarih, JsonElement Veri, string? Ozet);

/// <summary>
/// Hane dosyasındaki Kızılay sosyal yardım belgeleri. Sağlık ve gelir gibi özel nitelikli veri içerdiğinden
/// yalnızca kurucu, başkan ve sekreter erişir; her görüntüleme denetim izine yazılır. Ay Yazılım
/// </summary>
public static class SosyalFormEndpoints
{
    private static readonly string[] Turler = ["Basvuru", "AcikRiza", "IhtiyacTespit", "AyniTeslim"];

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/sosyal-formlar").RequireAuthorization("GorevYonetim").WithTags("Sosyal yardım formları");

        app.MapGet("/api/haneler/{haneId:guid}/formlar", async (Guid haneId, AppDbContext db) =>
            await db.SosyalFormlar.Where(x => x.HaneId == haneId).OrderByDescending(x => x.Tarih).ThenByDescending(x => x.OlusturmaTarihi)
                .Select(x => new { x.Id, x.Tur, x.Tarih, x.Ozet, TaramaVar = x.TaramaYolu != null, x.OlusturmaTarihi, x.GuncellemeTarihi }).ToListAsync())
            .RequireAuthorization("GorevYonetim").WithTags("Sosyal yardım formları");

        g.MapGet("/{id:guid}", async (Guid id, AppDbContext db, IslemKaydedici log) =>
        {
            var f = await db.SosyalFormlar.FindAsync(id);
            if (f is null) return Results.NotFound();
            log.Ekle("Goruntuledi", "SosyalForm", f.Id, f.Tur);
            await db.SaveChangesAsync();
            return Results.Ok(new { f.Id, f.HaneId, f.Tur, f.Tarih, f.Ozet, Veri = JsonDocument.Parse(f.Veri).RootElement, TaramaVar = f.TaramaYolu != null, f.OlusturmaTarihi, f.GuncellemeTarihi });
        });

        g.MapPost("/", async (SosyalFormIstegi i, HttpContext h, AppDbContext db, IslemKaydedici log) =>
        {
            if (Hata(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            if (!await db.Haneler.AnyAsync(x => x.Id == i.HaneId)) return Results.Problem("Hane bulunamadı.", statusCode: 404);
            var f = new SosyalForm { HaneId = i.HaneId, Tur = i.Tur, Tarih = i.Tarih, Veri = i.Veri.GetRawText(), Ozet = Kisa(i.Ozet), OlusturanId = h.User.Id() };
            db.SosyalFormlar.Add(f);
            log.Ekle("Olusturdu", "SosyalForm", f.Id, f.Tur);
            await db.SaveChangesAsync();
            return Results.Ok(new { f.Id });
        });

        g.MapPut("/{id:guid}", async (Guid id, SosyalFormIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            var f = await db.SosyalFormlar.FindAsync(id);
            if (f is null) return Results.NotFound();
            if (Hata(i) is { } hata) return Results.Problem(hata, statusCode: 400);
            f.Tarih = i.Tarih; f.Veri = i.Veri.GetRawText(); f.Ozet = Kisa(i.Ozet); f.GuncellemeTarihi = DateTime.UtcNow;
            log.Ekle("Guncelledi", "SosyalForm", f.Id, f.Tur);
            await db.SaveChangesAsync();
            return Results.Ok(new { f.Id });
        });

        g.MapDelete("/{id:guid}", async (Guid id, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var f = await db.SosyalFormlar.FindAsync(id);
            if (f is null) return Results.NotFound();
            depo.Sil(f.TaramaYolu);
            db.SosyalFormlar.Remove(f);
            log.Ekle("Sildi", "SosyalForm", id, f.Tur);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("Yonetici");

        // Islak imzalı taranmış belge (PDF / fotoğraf)
        g.MapPost("/{id:guid}/tarama", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, IslemKaydedici log, CancellationToken ct) =>
        {
            var f = await db.SosyalFormlar.FindAsync([id], ct);
            if (f is null) return Results.NotFound();
            if (dosya.ContentType is not ("application/pdf" or "image/jpeg" or "image/png") || dosya.Length > 25 * 1024 * 1024)
                return Results.Problem("PDF, JPG veya PNG; en fazla 25 MB.", statusCode: 400);
            depo.Sil(f.TaramaYolu);
            f.TaramaYolu = await depo.KaydetAsync(f.HaneId, dosya, ct);
            log.Ekle("TaramaYukledi", "SosyalForm", f.Id, f.Tur);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { taramaVar = true });
        }).DisableAntiforgery();

        g.MapGet("/{id:guid}/tarama", async (Guid id, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var f = await db.SosyalFormlar.FindAsync(id);
            if (f?.TaramaYolu is null) return Results.NotFound();
            var yol = depo.TamYol(f.TaramaYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            log.Ekle("TaramaGoruntuledi", "SosyalForm", f.Id, f.Tur);
            await db.SaveChangesAsync();
            var tur = yol.EndsWith(".pdf") ? "application/pdf" : yol.EndsWith(".png") ? "image/png" : "image/jpeg";
            return Results.File(yol, tur);
        });
    }

    private static string? Hata(SosyalFormIstegi i) =>
        !Turler.Contains(i.Tur) ? "Form türü geçersiz." :
        i.Veri.ValueKind != JsonValueKind.Object ? "Form verisi geçersiz." :
        i.Veri.GetRawText().Length > 200_000 ? "Form çok büyük." : null;

    private static string? Kisa(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim().Length > 200 ? s.Trim()[..200] : s.Trim();
}
