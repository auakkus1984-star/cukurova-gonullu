using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CukurovaGonullu.Api.Services;

/// <summary>
/// iPhone ve tarayıcı uygulamasına anlık bildirim (Web Push, RFC 8291 + VAPID RFC 8292).
/// Harici paket kullanmaz. Android uygulaması bildirimleri kendisi çeker; bu servis yalnızca
/// web aboneliği olan kişilere, yeni Bildirim kayıtlarını 10 saniyede bir gönderir.
/// VAPID anahtarı ilk çalışmada üretilir ve Ayarlar tablosunda saklanır.
/// </summary>
public class WebPushServisi(IServiceProvider sp, IConfiguration cfg, ILogger<WebPushServisi> log) : BackgroundService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private record VapidAnahtar(string Ozel, string Genel);
    private VapidAnahtar? _anahtar;
    private readonly SemaphoreSlim _kilit = new(1, 1);

    public async Task<string> GenelAnahtarAsync(AppDbContext db)
    {
        if (_anahtar is not null) return _anahtar.Genel;
        await _kilit.WaitAsync();
        try
        {
            if (_anahtar is not null) return _anahtar.Genel;
            var a = await db.Ayarlar.FindAsync("vapid");
            if (a is not null)
            {
                try { _anahtar = JsonSerializer.Deserialize<VapidAnahtar>(a.Deger); } catch (JsonException) { _anahtar = null; }
            }
            if (_anahtar is null)
            {
                using var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
                var p = ec.ExportParameters(true);
                _anahtar = new VapidAnahtar(B64(p.D!), B64([0x04, .. p.Q.X!, .. p.Q.Y!]));
                var deger = JsonSerializer.Serialize(_anahtar);
                if (a is null) db.Ayarlar.Add(new Ayar { Anahtar = "vapid", Deger = deger });
                else { a.Deger = deger; a.GuncellemeTarihi = DateTime.UtcNow; }
                await db.SaveChangesAsync();
            }
            return _anahtar!.Genel;
        }
        finally { _kilit.Release(); }
    }

    protected override async Task ExecuteAsync(CancellationToken dur)
    {
        await Task.Delay(TimeSpan.FromSeconds(15), dur);
        while (!dur.IsCancellationRequested)
        {
            try { await TurAsync(dur); }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Web bildirim turu başarısız"); }
            await Task.Delay(TimeSpan.FromSeconds(10), dur);
        }
    }

    private async Task TurAsync(CancellationToken dur)
    {
        using var kapsam = sp.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<AppDbContext>();
        var sinir = DateTime.UtcNow.AddMinutes(-30); // eski bildirimleri yağdırma
        var bekleyen = await db.Bildirimler
            .Where(b => !b.WebIletildi && !b.Okundu && b.Tarih > sinir && db.WebAbonelikler.Any(w => w.KullaniciId == b.KullaniciId))
            .OrderBy(b => b.Tarih).Take(200).ToListAsync(dur);
        if (bekleyen.Count == 0) return;

        await GenelAnahtarAsync(db);
        var kisiler = bekleyen.Select(b => b.KullaniciId).Distinct().ToList();
        var abonelikler = await db.WebAbonelikler.Where(w => kisiler.Contains(w.KullaniciId)).ToListAsync(dur);

        foreach (var b in bekleyen)
        {
            var hedef = b.Tur == "Gorev" && b.IlgiliId is { } g ? $"#/gorev/{g}"
                : b.Tur is "KanBagisi" or "Afet" ? "#/cagrilar" : "#/bildirimler";
            var yuk = JsonSerializer.SerializeToUtf8Bytes(new { id = b.Id, baslik = b.Baslik, metin = b.Metin, tur = b.Tur, hedef });
            foreach (var w in abonelikler.Where(x => x.KullaniciId == b.KullaniciId).ToList())
            {
                var sonuc = await GonderAsync(w, yuk, b.Tur is "KanBagisi" or "Afet", dur);
                if (sonuc is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                {
                    db.WebAbonelikler.Remove(w); // telefon aboneliği bırakmış
                    abonelikler.Remove(w);
                }
            }
            b.WebIletildi = true;
        }
        await db.SaveChangesAsync(dur);
    }

    private async Task<HttpStatusCode?> GonderAsync(WebAbonelik w, byte[] yuk, bool acil, CancellationToken dur)
    {
        try
        {
            var govde = Sifrele(yuk, Coz(w.P256dh), Coz(w.Auth));
            var uri = new Uri(w.Endpoint);
            using var istek = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new ByteArrayContent(govde) };
            istek.Content.Headers.ContentType = new("application/octet-stream");
            istek.Content.Headers.ContentEncoding.Add("aes128gcm");
            istek.Headers.TryAddWithoutValidation("TTL", "86400");
            istek.Headers.TryAddWithoutValidation("Urgency", acil ? "high" : "normal");
            istek.Headers.TryAddWithoutValidation("Authorization", $"vapid t={Jwt($"{uri.Scheme}://{uri.Host}")}, k={_anahtar!.Genel}");
            using var cevap = await Http.SendAsync(istek, dur);
            if (!cevap.IsSuccessStatusCode && cevap.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.Gone))
                log.LogWarning("Web bildirimi gönderilemedi: {Kod} {Host}", (int)cevap.StatusCode, uri.Host);
            return cevap.StatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CryptographicException or FormatException or UriFormatException)
        {
            log.LogWarning("Web bildirimi hatası: {Mesaj}", ex.Message);
            return null;
        }
    }

    private string Jwt(string aud)
    {
        var konu = cfg["Eposta:Kullanici"] is { Length: > 3 } e ? "mailto:" + e : "https://kizilaycukurovagonullu.com.tr";
        var bas = B64(Encoding.UTF8.GetBytes("{\"typ\":\"JWT\",\"alg\":\"ES256\"}"));
        var govde = B64(JsonSerializer.SerializeToUtf8Bytes(new { aud, exp = DateTimeOffset.UtcNow.AddHours(12).ToUnixTimeSeconds(), sub = konu }));
        var genel = Coz(_anahtar!.Genel);
        using var ec = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256, D = Coz(_anahtar.Ozel),
            Q = new ECPoint { X = genel[1..33], Y = genel[33..65] },
        });
        var imza = ec.SignData(Encoding.ASCII.GetBytes(bas + "." + govde), HashAlgorithmName.SHA256); // IEEE P1363 (r||s)
        return bas + "." + govde + "." + B64(imza);
    }

    /// <summary>RFC 8291 aes128gcm içerik şifrelemesi.</summary>
    private static byte[] Sifrele(byte[] yuk, byte[] uaGenel, byte[] authSir)
    {
        if (uaGenel.Length != 65 || authSir.Length != 16) throw new CryptographicException("Abonelik anahtarı geçersiz.");
        using var ua = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = uaGenel[1..33], Y = uaGenel[33..65] },
        });
        using var gecici = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var gp = gecici.ExportParameters(false);
        byte[] asGenel = [0x04, .. gp.Q.X!, .. gp.Q.Y!];
        var ecdh = gecici.DeriveRawSecretAgreement(ua.PublicKey);

        var anahtarBilgi = Birlestir(Encoding.ASCII.GetBytes("WebPush: info\0"), uaGenel, asGenel);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ecdh, 32, authSir, anahtarBilgi);
        var tuz = RandomNumberGenerator.GetBytes(16);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, tuz, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, tuz, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        var duz = new byte[yuk.Length + 1];
        yuk.CopyTo(duz, 0);
        duz[^1] = 0x02; // son kayıt ayracı
        var sifreli = new byte[duz.Length];
        var etiket = new byte[16];
        using (var gcm = new AesGcm(cek, 16)) gcm.Encrypt(nonce, duz, sifreli, etiket);

        var rs = new byte[] { 0, 0, 0x10, 0 }; // 4096
        return Birlestir(tuz, rs, [(byte)asGenel.Length], asGenel, sifreli, etiket);
    }

    private static byte[] Birlestir(params byte[][] parcalar)
    {
        var s = new byte[parcalar.Sum(p => p.Length)];
        var i = 0;
        foreach (var p in parcalar) { p.CopyTo(s, i); i += p.Length; }
        return s;
    }

    public static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static byte[] Coz(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
