using System.Text.Json;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;

namespace CukurovaGonullu.Api.Endpoints;

public record KayanYazi(string Metin, bool Aktif);

/// <summary>Başkanın masaüstünden değiştirebildiği, APK'nın altında kayan mesaj.</summary>
public static class AyarEndpoints
{
    private const string Anahtar = "kayan-yazi";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    public static readonly KayanYazi Varsayilan = new(
        "🩸 İyi ki varsın **KAN** dostum, **SENİNLE TAMAMLANDIK…** Aramıza hoş geldin! ❤️ — **Yıldıray ÖZBEK**, Türk Kızılay Adana Çukurova Şube Başkanı",
        true);

    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/ayarlar").WithTags("Ayarlar").RequireAuthorization();

        g.MapGet("/kayan-yazi", async (AppDbContext db) =>
        {
            var a = await db.Ayarlar.FindAsync(Anahtar);
            if (a is null) return Results.Ok(Varsayilan);
            try { return Results.Ok(JsonSerializer.Deserialize<KayanYazi>(a.Deger, WebJson) ?? Varsayilan); }
            catch (JsonException) { return Results.Ok(Varsayilan); }
        });

        g.MapPut("/kayan-yazi", async (KayanYazi i, AppDbContext db, IslemKaydedici log) =>
        {
            var metin = (i.Metin ?? "").Trim();
            if (i.Aktif && metin.Length < 3) return Results.Problem("Kayan yazı boş olamaz.", statusCode: 400);
            if (metin.Length > 500) return Results.Problem("Kayan yazı en fazla 500 karakter olabilir.", statusCode: 400);
            var yeni = new KayanYazi(metin, i.Aktif);
            var a = await db.Ayarlar.FindAsync(Anahtar);
            if (a is null) { a = new Ayar { Anahtar = Anahtar }; db.Ayarlar.Add(a); }
            a.Deger = JsonSerializer.Serialize(yeni, WebJson);
            a.GuncellemeTarihi = DateTime.UtcNow;
            log.Ekle("Guncelledi", "Ayar", null, "Kayan yazı");
            await db.SaveChangesAsync();
            return Results.Ok(yeni);
        }).RequireAuthorization("Yonetici");
    }
}
