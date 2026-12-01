using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CukurovaGonullu.Api.Data;
using CukurovaGonullu.Api.Models;

namespace CukurovaGonullu.Api.Services;

/// <summary>Bağlantının yenileme anahtarı geçersiz: kullanıcının yeniden "Microsoft ile bağlan" demesi gerekir.</summary>
public class BaglantiSuresiDolduException(string m) : Exception(m);

/// <summary>Graph çağrısı başarısız (durum kodu + Microsoft'un mesajı).</summary>
public class GraphHatasi(int kod, string m) : Exception(m) { public int Kod { get; } = kod; }

/// <summary>
/// Kurum maili (Microsoft 365) erişimi. Kullanıcı kendi kurum hesabıyla Microsoft'un sayfasında oturum açar;
/// sistem şifre görmez, yalnızca Microsoft'un verdiği yenileme anahtarını şifreleyerek saklar. Ay Yazılım
/// </summary>
public class MicrosoftPosta
{
    public const string Kapsam = "offline_access User.Read Mail.ReadWrite Mail.Send";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private const string Graph = "https://graph.microsoft.com/v1.0";

    private readonly string _clientId, _secret, _tenant;
    public string DonusAdresi { get; }
    private readonly byte[] _anahtar;
    private readonly ConcurrentDictionary<string, (Guid Kid, string Dogrulayici, DateTime Son)> _durumlar = new();
    private readonly ConcurrentDictionary<Guid, (string Token, DateTime Bitis)> _erisim = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _kilitler = new();
    private readonly IServiceScopeFactory _scope;

    public MicrosoftPosta(IConfiguration cfg, JwtAyarlari jwt, IServiceScopeFactory scope)
    {
        _clientId = cfg["MicrosoftGraph:ClientId"]?.Trim() ?? "";
        _secret = cfg["MicrosoftGraph:ClientSecret"]?.Trim() ?? "";
        _tenant = string.IsNullOrWhiteSpace(cfg["MicrosoftGraph:TenantId"]) ? "organizations" : cfg["MicrosoftGraph:TenantId"]!.Trim();
        DonusAdresi = string.IsNullOrWhiteSpace(cfg["MicrosoftGraph:DonusAdresi"])
            ? "https://kizilaycukurovagonullu.com.tr/api/eposta/ms/donus" : cfg["MicrosoftGraph:DonusAdresi"]!.Trim();
        _anahtar = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(jwt.Anahtar + "|eposta"), 32,
            info: Encoding.UTF8.GetBytes("cukurova-gonullu/eposta-yenileme"));
        _scope = scope;
    }

    public bool Etkin => _clientId.Length > 0 && _secret.Length > 0;

    // ---------------- OAuth (PKCE) ----------------

    public string BaslatAdresi(Guid kullaniciId)
    {
        foreach (var (k, v) in _durumlar) if (v.Son < DateTime.UtcNow) _durumlar.TryRemove(k, out _);
        var durum = B64Url(RandomNumberGenerator.GetBytes(24));
        var dogrulayici = B64Url(RandomNumberGenerator.GetBytes(48));
        var meydan = B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(dogrulayici)));
        _durumlar[durum] = (kullaniciId, dogrulayici, DateTime.UtcNow.AddMinutes(15));
        var q = new Dictionary<string, string>
        {
            ["client_id"] = _clientId, ["response_type"] = "code", ["redirect_uri"] = DonusAdresi,
            ["response_mode"] = "query", ["scope"] = Kapsam, ["state"] = durum,
            ["code_challenge"] = meydan, ["code_challenge_method"] = "S256", ["prompt"] = "select_account",
        };
        return $"https://login.microsoftonline.com/{_tenant}/oauth2/v2.0/authorize?" +
               string.Join("&", q.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}"));
    }

    public (Guid Kid, string Dogrulayici)? DurumAl(string? durum)
    {
        if (durum is null || !_durumlar.TryRemove(durum, out var v) || v.Son < DateTime.UtcNow) return null;
        return (v.Kid, v.Dogrulayici);
    }

    public async Task<(string Erisim, string Yenileme, int Sure)> KodTakasAsync(string kod, string dogrulayici, CancellationToken ct)
    {
        var j = await TokenAsync(new()
        {
            ["grant_type"] = "authorization_code", ["code"] = kod, ["redirect_uri"] = DonusAdresi,
            ["code_verifier"] = dogrulayici, ["scope"] = Kapsam,
        }, ct);
        return (j["access_token"]!.GetValue<string>(), j["refresh_token"]?.GetValue<string>() ?? "", j["expires_in"]?.GetValue<int>() ?? 3600);
    }

    private async Task<JsonObject> TokenAsync(Dictionary<string, string> alanlar, CancellationToken ct)
    {
        alanlar["client_id"] = _clientId;
        alanlar["client_secret"] = _secret;
        using var yanit = await Http.PostAsync($"https://login.microsoftonline.com/{_tenant}/oauth2/v2.0/token",
            new FormUrlEncodedContent(alanlar), ct);
        var metin = await yanit.Content.ReadAsStringAsync(ct);
        var j = JsonNode.Parse(metin) as JsonObject ?? new JsonObject();
        if (yanit.IsSuccessStatusCode) return j;
        var hata = j["error"]?.GetValue<string>() ?? "";
        var aciklama = j["error_description"]?.GetValue<string>() ?? metin;
        if (hata is "invalid_grant" or "interaction_required")
            throw new BaglantiSuresiDolduException("Microsoft bağlantısının süresi dolmuş; lütfen yeniden bağlanın.");
        throw new GraphHatasi((int)yanit.StatusCode, MicrosoftHataMetni(aciklama));
    }

    public static string MicrosoftHataMetni(string aciklama)
    {
        if (aciklama.Contains("AADSTS90094") || aciklama.Contains("AADSTS65001") || aciklama.Contains("AADSTS90095"))
            return "Kurumunuz bu uygulama için yönetici onayı istiyor. Kızılay Bilgi İşlem'in tek seferlik onay vermesi gerekiyor.";
        if (aciklama.Contains("AADSTS50020") || aciklama.Contains("AADSTS50194"))
            return "Bu hesap uygulamanın kayıtlı olduğu kuruma ait değil. Uygulama kaydında 'Herhangi bir kuruluş dizini' seçilmeli.";
        if (aciklama.Contains("AADSTS7000215") || aciklama.Contains("AADSTS7000222"))
            return "Uygulama gizli anahtarı (client secret) hatalı veya süresi dolmuş.";
        if (aciklama.Contains("AADSTS50011"))
            return "Yönlendirme adresi uygulama kaydındakiyle aynı değil.";
        var satir = aciklama.Split('\n')[0].Trim();
        return satir.Length > 300 ? satir[..300] : satir;
    }

    // ---------------- Şifreleme ----------------

    public string Sifrele(string duz)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var veri = Encoding.UTF8.GetBytes(duz);
        var sifreli = new byte[veri.Length];
        var etiket = new byte[16];
        using var aes = new AesGcm(_anahtar, 16);
        aes.Encrypt(nonce, veri, sifreli, etiket);
        var hepsi = new byte[28 + sifreli.Length];
        nonce.CopyTo(hepsi, 0); etiket.CopyTo(hepsi, 12); sifreli.CopyTo(hepsi, 28);
        return Convert.ToBase64String(hepsi);
    }

    private string Coz(string kodlu)
    {
        var b = Convert.FromBase64String(kodlu);
        var duz = new byte[b.Length - 28];
        using var aes = new AesGcm(_anahtar, 16);
        aes.Decrypt(b.AsSpan(0, 12), b.AsSpan(28), b.AsSpan(12, 16), duz);
        return Encoding.UTF8.GetString(duz);
    }

    // ---------------- Erişim anahtarı ----------------

    public void Unut(Guid baglantiId) => _erisim.TryRemove(baglantiId, out _);

    public void Hatirla(Guid baglantiId, string token, int sure) =>
        _erisim[baglantiId] = (token, DateTime.UtcNow.AddSeconds(Math.Max(60, sure - 120)));

    public async Task<string> ErisimAsync(EpostaBaglanti b, CancellationToken ct)
    {
        if (_erisim.TryGetValue(b.Id, out var e) && e.Bitis > DateTime.UtcNow) return e.Token;
        var kilit = _kilitler.GetOrAdd(b.Id, _ => new SemaphoreSlim(1, 1));
        await kilit.WaitAsync(ct);
        try
        {
            if (_erisim.TryGetValue(b.Id, out e) && e.Bitis > DateTime.UtcNow) return e.Token;
            using var scope = _scope.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var kayit = await db.EpostaBaglantilari.FindAsync([b.Id], ct)
                        ?? throw new BaglantiSuresiDolduException("Bağlantı bulunamadı.");
            string yenileme;
            try { yenileme = Coz(kayit.YenilemeSifreli); }
            catch { throw new BaglantiSuresiDolduException("Bağlantı anahtarı çözülemedi; lütfen yeniden bağlanın."); }
            var j = await TokenAsync(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = yenileme, ["scope"] = Kapsam }, ct);
            var token = j["access_token"]!.GetValue<string>();
            if (j["refresh_token"]?.GetValue<string>() is { Length: > 0 } yeni && yeni != yenileme)
                kayit.YenilemeSifreli = Sifrele(yeni);
            kayit.SonKullanim = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            Hatirla(b.Id, token, j["expires_in"]?.GetValue<int>() ?? 3600);
            return token;
        }
        finally { kilit.Release(); }
    }

    // ---------------- Graph ----------------

    public async Task<HttpResponseMessage> IstekAsync(string token, HttpMethod yontem, string yol, object? govde, CancellationToken ct, bool sessizHata = false)
    {
        using var istek = new HttpRequestMessage(yontem, yol.StartsWith("http") ? yol : Graph + yol);
        istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        istek.Headers.TryAddWithoutValidation("Prefer", "outlook.body-content-type=\"html\"");
        if (govde is not null)
            istek.Content = new StringContent(govde is JsonNode n ? n.ToJsonString() : JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");
        var yanit = await Http.SendAsync(istek, HttpCompletionOption.ResponseHeadersRead, ct);
        if (yanit.IsSuccessStatusCode || sessizHata) return yanit;
        var metin = await yanit.Content.ReadAsStringAsync(ct);
        var kod = (int)yanit.StatusCode;
        yanit.Dispose();
        string mesaj;
        try { mesaj = JsonNode.Parse(metin)?["error"]?["message"]?.GetValue<string>() ?? metin; } catch { mesaj = metin; }
        if (kod == 401) throw new BaglantiSuresiDolduException("Microsoft oturumu geçersiz; lütfen yeniden bağlanın.");
        throw new GraphHatasi(kod, mesaj.Length > 300 ? mesaj[..300] : mesaj);
    }

    public async Task<JsonNode?> JsonAsync(string token, HttpMethod yontem, string yol, object? govde, CancellationToken ct)
    {
        using var y = await IstekAsync(token, yontem, yol, govde, ct);
        var metin = await y.Content.ReadAsStringAsync(ct);
        return string.IsNullOrWhiteSpace(metin) ? null : JsonNode.Parse(metin);
    }

    public async Task<byte[]> BaytAsync(string token, string yol, CancellationToken ct)
    {
        using var y = await IstekAsync(token, HttpMethod.Get, yol, null, ct);
        return await y.Content.ReadAsByteArrayAsync(ct);
    }

    private static string B64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
