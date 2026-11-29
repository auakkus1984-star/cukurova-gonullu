using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace CukurovaGonullu.Api.Services;

/// <summary>
/// Giriş doğrulama kodlarını e-postayla gönderir (Gmail uygulama şifresi veya başka bir SMTP).
/// .env: EPOSTA_SUNUCU, EPOSTA_PORT, EPOSTA_KULLANICI, EPOSTA_SIFRE, DOGRULAMA_ZORUNLU
/// </summary>
public class EpostaServisi(IConfiguration cfg, ILogger<EpostaServisi> log)
{
    private string? Sunucu => cfg["Eposta:Sunucu"] is { Length: > 0 } s ? s : null;
    private int Port => int.TryParse(cfg["Eposta:Port"], out var p) ? p : 587;
    private string? Kullanici => cfg["Eposta:Kullanici"] is { Length: > 0 } k ? k : null;
    private string? Sifre => cfg["Eposta:Sifre"] is { Length: > 0 } s ? s.Replace(" ", "") : null;

    /// <summary>E-posta ayarı yapıldıysa kod sistemi devrededir.</summary>
    public bool Hazir => Sunucu is not null && Kullanici is not null && Sifre is not null;

    /// <summary>Açıksa e-postası olmayan kullanıcı giremez (herkesin e-postası girildikten sonra açılır).</summary>
    public bool Zorunlu => Hazir && string.Equals(cfg["Dogrulama:Zorunlu"], "true", StringComparison.OrdinalIgnoreCase);

    public static string Ozet(string kod) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("ckr-dogrulama|" + kod)));

    public static string YeniKod() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public static string Maskele(string eposta)
    {
        var at = eposta.IndexOf('@');
        if (at <= 1) return "***" + (at >= 0 ? eposta[at..] : "");
        return eposta[..2] + new string('*', Math.Max(2, at - 2)) + eposta[at..];
    }

    public async Task<bool> KodGonderAsync(string alici, string adSoyad, string kod, bool sifreSifirlama = false)
    {
        if (!Hazir) return false;
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:460px;margin:auto;border:1px solid #eee;border-radius:12px;overflow:hidden">
              <div style="background:#B3122B;color:#fff;padding:16px 20px"><b style="font-size:17px">TÜRK KIZILAY</b><br>Adana Çukurova Şubesi · Çukurova Gönüllü</div>
              <div style="padding:22px 20px;color:#1F1A1B">
                <p>Merhaba {WebUtility.HtmlEncode(adSoyad)},</p>
                <p>{(sifreSifirlama ? "Şifre yenileme kodunuz:" : "Giriş doğrulama kodunuz:")}</p>
                <p style="font-size:34px;font-weight:800;letter-spacing:8px;color:#B3122B;margin:8px 0">{kod}</p>
                <p style="color:#6E6466;font-size:13px">Kod 5 dakika geçerlidir. {(sifreSifirlama ? "Şifre yenilemeyi siz istemediyseniz bu e-postayı dikkate almayın; şifreniz değişmez." : "Bu girişi siz yapmadıysanız kodu kimseyle paylaşmayın ve şifrenizi değiştirin.")}</p>
              </div>
            </div>
            """;
        try
        {
            using var smtp = new SmtpClient(Sunucu!, Port) { EnableSsl = true, Credentials = new NetworkCredential(Kullanici, Sifre), Timeout = 15000 };
            using var m = new MailMessage(new MailAddress(Kullanici!, "Kızılay Çukurova Gönüllü"), new MailAddress(alici))
            {
                Subject = sifreSifirlama ? $"Şifre yenileme kodunuz: {kod}" : $"Giriş kodunuz: {kod}", Body = html, IsBodyHtml = true,
                SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8,
            };
            await smtp.SendMailAsync(m);
            return true;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Doğrulama e-postası gönderilemedi: {Alici}", Maskele(alici));
            return false;
        }
    }
}
