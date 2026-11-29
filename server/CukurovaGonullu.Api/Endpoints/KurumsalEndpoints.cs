using System.Net;
using System.Text.Json;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using CukurovaGonullu.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Endpoints;

public record HakkimizdaAyari(string Baslik, string Metin, int KurulusYili);
public record TarihceIstegi(int Yil, string Baslik, string? Metin, int Sira);
public record KadroIstegi(string AdSoyad, string Gorev, string Kurul, string? Mesaj, int Sira, bool Aktif = true);
public record MesajIstegi(string? AdSoyad, string? Eposta, string? Telefon, string? Konu, string? Metin, bool Isimsiz, bool KvkkOnay, string? Web);
public record MesajDurumIstegi(string Durum);
public record MesajCevapIstegi(string Metin);

/// <summary>Vitrinin kurumsal yüzü: hakkımızda + tarihçe, yönetim kadrosu, "Önerileriniz" mesaj kutusu. Ay Yazılım</summary>
public static class KurumsalEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] Kurullar = ["Baskan", "YonetimKurulu", "DenetimKurulu", "DivanKurulu", "Diger"];
    private static readonly string[] Konular = ["Oneri", "Tesekkur", "Sikayet", "IsBirligi", "Diger"];
    private static readonly string[] Durumlar = ["Yeni", "Okundu", "Cevaplandi", "Arsiv"];
    public static readonly Dictionary<string, string> KonuAdi = new()
    {
        ["Oneri"] = "Öneri", ["Tesekkur"] = "Teşekkür", ["Sikayet"] = "Şikâyet", ["IsBirligi"] = "İş birliği", ["Diger"] = "Diğer",
    };
    private static readonly HakkimizdaAyari VarsayilanHakkimizda = new(
        "2018'den beri Çukurova'da",
        "Türk Kızılay Adana Çukurova Şubesi 2018 yılında kuruldu. O günden bu yana gönüllülerimizle birlikte ihtiyaç sahiplerine yardım ulaştırıyor, kan bağışı kampanyaları düzenliyor ve afet anlarında bölgemizin yanında oluyoruz.\n\nİyilik birlikte büyür; her gönüllümüz bu hikâyenin bir parçası.",
        2018);

    private static async Task<HakkimizdaAyari> HakkimizdaAsync(AppDbContext db)
    {
        var a = await db.Ayarlar.FindAsync("hakkimizda");
        if (a is null) return VarsayilanHakkimizda;
        try { return JsonSerializer.Deserialize<HakkimizdaAyari>(a.Deger, Json) ?? VarsayilanHakkimizda; } catch (JsonException) { return VarsayilanHakkimizda; }
    }
    private static object KadroOzet(KadroUyesi k) => new { k.Id, k.AdSoyad, k.Gorev, k.Kurul, k.Mesaj, k.Sira, k.Aktif, FotoVar = k.FotoYolu != null };

    public static void Map(WebApplication app)
    {
        // ================= Herkese açık =================
        app.MapGet("/api/kurumsal", async (AppDbContext db) => new
        {
            hakkimizda = await HakkimizdaAsync(db),
            tarihce = await db.TarihceOlaylari.OrderBy(x => x.Yil).ThenBy(x => x.Sira).Select(x => new { x.Id, x.Yil, x.Baslik, x.Metin }).ToListAsync(),
            kadro = (await db.KadroUyeleri.Where(x => x.Aktif).ToListAsync())
                .OrderBy(x => Array.IndexOf(Kurullar, x.Kurul)).ThenBy(x => x.Sira).ThenBy(x => x.AdSoyad).Select(KadroOzet),
        }).AllowAnonymous().RequireRateLimiting("vitrin").WithTags("Kurumsal");

        app.MapGet("/api/kurumsal/kadro/{id:guid}/foto", async (Guid id, HttpContext h, AppDbContext db, MedyaDeposu depo) =>
        {
            var k = await db.KadroUyeleri.FindAsync(id);
            if (k?.FotoYolu is null || (!k.Aktif && h.User.Identity?.IsAuthenticated != true)) return Results.NotFound();
            var yol = depo.TamYol(k.FotoYolu);
            if (!File.Exists(yol)) return Results.NotFound();
            h.Response.Headers.CacheControl = "public, max-age=3600";
            return Results.File(yol, k.FotoYolu.EndsWith(".png") ? "image/png" : k.FotoYolu.EndsWith(".webp") ? "image/webp" : "image/jpeg");
        }).AllowAnonymous().WithTags("Kurumsal");

        // "Önerileriniz bizim için çok önemli"
        app.MapPost("/api/mesajlar", async (MesajIstegi i, HttpContext h, AppDbContext db, EpostaServisi eposta) =>
        {
            if (!string.IsNullOrEmpty(i.Web)) return Results.Ok(new { mesaj = "Mesajınız alındı. Teşekkür ederiz." }); // bot tuzağı
            var metin = (i.Metin ?? "").Trim();
            if (metin.Length < 10) return Results.Problem("Mesajınızı biraz daha açık yazın (en az 10 karakter).", statusCode: 400);
            if (metin.Length > 3000) return Results.Problem("Mesaj en fazla 3000 karakter olabilir.", statusCode: 400);
            if (!i.KvkkOnay) return Results.Problem("KVKK aydınlatma metnini onaylayın.", statusCode: 400);
            var ep = string.IsNullOrWhiteSpace(i.Eposta) ? null : i.Eposta.Trim().ToLowerInvariant();
            if (ep is not null && !KullaniciEndpoints.EpostaGecerli(ep)) return Results.Problem("E-posta adresi geçersiz.", statusCode: 400);
            var m = new IletisimMesaji
            {
                Isimsiz = i.Isimsiz, AdSoyad = i.Isimsiz ? null : Kisalt(i.AdSoyad, 120),
                Eposta = i.Isimsiz ? null : ep, Telefon = i.Isimsiz ? null : Kisalt(i.Telefon, 30),
                Konu = Konular.Contains(i.Konu) ? i.Konu! : "Oneri", Metin = metin,
                IpAdresi = h.Connection.RemoteIpAddress?.ToString(),
            };
            db.IletisimMesajlari.Add(m);
            var yonetim = await db.Kullanicilar.Where(x => x.Aktif && (x.Rol == Rol.Admin || x.Rol == Rol.Baskan || x.Rol == Rol.Sekreter)).ToListAsync();
            var ozet = metin.Length > 120 ? metin[..120] + "…" : metin;
            foreach (var y in yonetim)
                db.Bildirimler.Add(new Bildirim { KullaniciId = y.Id, Tur = "Mesaj", Baslik = $"Yeni mesaj: {KonuAdi[m.Konu]}", Metin = $"{(m.Isimsiz ? "İsimsiz" : m.AdSoyad ?? "Ziyaretçi")}: {ozet}", IlgiliId = m.Id });
            await db.SaveChangesAsync();
            var html = $"""
                <p>Web sitesindeki <b>“Önerileriniz bizim için çok önemli”</b> kutusundan yeni bir mesaj geldi.</p>
                <p style="color:#6E6466">Konu: <b>{KonuAdi[m.Konu]}</b><br>Gönderen: {WebUtility.HtmlEncode(m.Isimsiz ? "İsimsiz" : m.AdSoyad ?? "—")}</p>
                <blockquote style="border-left:3px solid #B3122B;margin:10px 0;padding:6px 12px;white-space:pre-line">{WebUtility.HtmlEncode(metin)}</blockquote>
                <p><a href="https://kizilaycukurovagonullu.com.tr/panel/#/mesajlar/{m.Id}">Panelde aç ve cevapla</a></p>
                """;
            _ = Task.Run(async () =>
            {
                foreach (var y in yonetim.Where(x => KullaniciEndpoints.EpostaGecerli(x.Eposta)))
                    await eposta.BilgiGonderAsync(y.Eposta!, $"Web sitesinden yeni mesaj · {KonuAdi[m.Konu]}", html);
            });
            return Results.Ok(new { mesaj = "Mesajınız bize ulaştı. Görüşünüz için teşekkür ederiz ❤️" + (m.Eposta is not null ? " Gerekirse e-postanıza dönüş yapacağız." : "") });
        }).AllowAnonymous().RequireRateLimiting("mesaj").WithTags("Mesajlar");

        // ================= Yönetim =================
        var kg = app.MapGroup("/api/kurumsal").RequireAuthorization("GorevYonetim").WithTags("Kurumsal");

        kg.MapPut("/hakkimizda", async (HakkimizdaAyari i, AppDbContext db, IslemKaydedici log) =>
        {
            if (string.IsNullOrWhiteSpace(i.Baslik) || string.IsNullOrWhiteSpace(i.Metin)) return Results.Problem("Başlık ve metin boş olamaz.", statusCode: 400);
            if (i.KurulusYili is < 1868 or > 2100) return Results.Problem("Kuruluş yılı geçersiz.", statusCode: 400);
            var v = new HakkimizdaAyari(i.Baslik.Trim(), i.Metin.Trim(), i.KurulusYili);
            var a = await db.Ayarlar.FindAsync("hakkimizda");
            if (a is null) db.Ayarlar.Add(new Ayar { Anahtar = "hakkimizda", Deger = JsonSerializer.Serialize(v, Json) });
            else { a.Deger = JsonSerializer.Serialize(v, Json); a.GuncellemeTarihi = DateTime.UtcNow; }
            log.Ekle("Guncelledi", "Hakkimizda", null);
            await db.SaveChangesAsync();
            return Results.Ok(v);
        });

        kg.MapPost("/tarihce", async (TarihceIstegi i, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(i.Baslik)) return Results.Problem("Başlık yazın.", statusCode: 400);
            var t = new TarihceOlayi { Yil = i.Yil, Baslik = i.Baslik.Trim(), Metin = i.Metin?.Trim(), Sira = i.Sira };
            db.TarihceOlaylari.Add(t); await db.SaveChangesAsync(); return Results.Ok(t);
        });
        kg.MapPut("/tarihce/{id:guid}", async (Guid id, TarihceIstegi i, AppDbContext db) =>
        {
            var t = await db.TarihceOlaylari.FindAsync(id);
            if (t is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(i.Baslik)) return Results.Problem("Başlık yazın.", statusCode: 400);
            t.Yil = i.Yil; t.Baslik = i.Baslik.Trim(); t.Metin = i.Metin?.Trim(); t.Sira = i.Sira;
            await db.SaveChangesAsync(); return Results.Ok(t);
        });
        kg.MapDelete("/tarihce/{id:guid}", async (Guid id, AppDbContext db) =>
        {
            await db.TarihceOlaylari.Where(x => x.Id == id).ExecuteDeleteAsync(); return Results.NoContent();
        });

        kg.MapGet("/kadro", async (AppDbContext db) => (await db.KadroUyeleri.ToListAsync())
            .OrderBy(x => Array.IndexOf(Kurullar, x.Kurul)).ThenBy(x => x.Sira).ThenBy(x => x.AdSoyad).Select(KadroOzet));
        kg.MapPost("/kadro", async (KadroIstegi i, AppDbContext db, IslemKaydedici log) =>
        {
            if (KadroHata(i) is { } h) return Results.Problem(h, statusCode: 400);
            var u = new KadroUyesi(); KadroUygula(u, i);
            db.KadroUyeleri.Add(u); log.Ekle("Olusturdu", "Kadro", u.Id, u.AdSoyad);
            await db.SaveChangesAsync(); return Results.Ok(KadroOzet(u));
        });
        kg.MapPut("/kadro/{id:guid}", async (Guid id, KadroIstegi i, AppDbContext db) =>
        {
            var u = await db.KadroUyeleri.FindAsync(id);
            if (u is null) return Results.NotFound();
            if (KadroHata(i) is { } h) return Results.Problem(h, statusCode: 400);
            KadroUygula(u, i); await db.SaveChangesAsync(); return Results.Ok(KadroOzet(u));
        });
        kg.MapDelete("/kadro/{id:guid}", async (Guid id, AppDbContext db, MedyaDeposu depo, IslemKaydedici log) =>
        {
            var u = await db.KadroUyeleri.FindAsync(id);
            if (u is null) return Results.NotFound();
            depo.Sil(u.FotoYolu); db.KadroUyeleri.Remove(u); log.Ekle("Sildi", "Kadro", id, u.AdSoyad);
            await db.SaveChangesAsync(); return Results.NoContent();
        });
        kg.MapPost("/kadro/{id:guid}/foto", async (Guid id, IFormFile dosya, AppDbContext db, MedyaDeposu depo, CancellationToken ct) =>
        {
            var u = await db.KadroUyeleri.FindAsync([id], ct);
            if (u is null) return Results.NotFound();
            if (!MedyaDeposu.ProfilTurleri.Contains(dosya.ContentType) || dosya.Length > MedyaDeposu.ProfilMaxBayt)
                return Results.Problem("JPG, PNG veya WEBP, en fazla 5 MB.", statusCode: 400);
            u.FotoYolu = await depo.ProfilKaydetAsync(id, dosya, u.FotoYolu, ct);
            await db.SaveChangesAsync(ct);
            return Results.Ok(KadroOzet(u));
        }).DisableAntiforgery();
        kg.MapDelete("/kadro/{id:guid}/foto", async (Guid id, AppDbContext db, MedyaDeposu depo) =>
        {
            var u = await db.KadroUyeleri.FindAsync(id);
            if (u is null) return Results.NotFound();
            depo.Sil(u.FotoYolu); u.FotoYolu = null; await db.SaveChangesAsync(); return Results.Ok(KadroOzet(u));
        });

        var mg = app.MapGroup("/api/mesajlar").RequireAuthorization("GorevYonetim").WithTags("Mesajlar");
        mg.MapGet("/", async (string? durum, AppDbContext db) =>
        {
            var q = db.IletisimMesajlari.AsQueryable();
            q = string.IsNullOrEmpty(durum) ? q.Where(x => x.Durum != "Arsiv") : q.Where(x => x.Durum == durum);
            return await q.OrderByDescending(x => x.Tarih).Take(500).ToListAsync();
        });
        mg.MapGet("/sayi", async (AppDbContext db) => new { yeni = await db.IletisimMesajlari.CountAsync(x => x.Durum == "Yeni") });
        mg.MapGet("/{id:guid}", async (Guid id, AppDbContext db) =>
        {
            var x = await db.IletisimMesajlari.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (x.Durum == "Yeni") { x.Durum = "Okundu"; await db.SaveChangesAsync(); }
            return Results.Ok(x);
        });
        mg.MapPost("/{id:guid}/durum", async (Guid id, MesajDurumIstegi i, AppDbContext db) =>
        {
            var x = await db.IletisimMesajlari.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (!Durumlar.Contains(i.Durum)) return Results.Problem("Durum geçersiz.", statusCode: 400);
            x.Durum = i.Durum; await db.SaveChangesAsync(); return Results.Ok(x);
        });
        mg.MapPost("/{id:guid}/cevap", async (Guid id, MesajCevapIstegi i, HttpContext h, AppDbContext db, EpostaServisi eposta, IslemKaydedici log) =>
        {
            var x = await db.IletisimMesajlari.FindAsync(id);
            if (x is null) return Results.NotFound();
            if (x.Eposta is null) return Results.Problem("Gönderen e-posta bırakmamış; cevap e-postayla gönderilemez.", statusCode: 400);
            var cevap = (i.Metin ?? "").Trim();
            if (cevap.Length < 3) return Results.Problem("Cevabınızı yazın.", statusCode: 400);
            var ben = await db.Kullanicilar.FindAsync(h.User.Id());
            var html = $"""
                <p>Merhaba {WebUtility.HtmlEncode(x.AdSoyad ?? "")},</p>
                <p>Şubemize ilettiğiniz mesaj için teşekkür ederiz.</p>
                <div style="white-space:pre-line;margin:12px 0">{WebUtility.HtmlEncode(cevap)}</div>
                <p>Saygılarımızla,<br><b>{WebUtility.HtmlEncode(ben?.AdSoyad ?? "")}</b><br>Türk Kızılay Adana Çukurova Şubesi</p>
                <p style="color:#6E6466;font-size:12.5px;border-top:1px solid #eee;padding-top:8px;margin-top:16px">Mesajınız ({x.Tarih.ToLocalTime():dd.MM.yyyy}):<br><span style="white-space:pre-line">{WebUtility.HtmlEncode(x.Metin)}</span></p>
                """;
            if (!await eposta.BilgiGonderAsync(x.Eposta, "Kızılay Çukurova Şubesi · mesajınıza cevap", html))
                return Results.Problem("Cevap e-postası gönderilemedi. Biraz sonra tekrar deneyin.", statusCode: 503);
            x.Cevap = cevap; x.CevaplayanId = ben?.Id; x.CevapTarihi = DateTime.UtcNow; x.Durum = "Cevaplandi";
            log.Ekle("Cevapladi", "Mesaj", x.Id);
            await db.SaveChangesAsync();
            return Results.Ok(x);
        });
    }

    private static string? Kisalt(string? s, int n) => string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length > n ? s.Trim()[..n] : s.Trim());

    private static string? KadroHata(KadroIstegi i) =>
        string.IsNullOrWhiteSpace(i.AdSoyad) ? "Ad soyad yazın." :
        string.IsNullOrWhiteSpace(i.Gorev) ? "Görevi yazın." :
        !Kurullar.Contains(i.Kurul) ? "Kurul geçersiz." : null;

    private static void KadroUygula(KadroUyesi u, KadroIstegi i)
    {
        u.AdSoyad = i.AdSoyad.Trim(); u.Gorev = i.Gorev.Trim(); u.Kurul = i.Kurul; u.Mesaj = i.Mesaj?.Trim(); u.Sira = i.Sira; u.Aktif = i.Aktif;
    }
}
