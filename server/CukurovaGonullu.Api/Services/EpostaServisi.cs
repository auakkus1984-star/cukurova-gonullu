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

    private static string Kabuk(string icerik) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:auto;border:1px solid #eee;border-radius:12px;overflow:hidden">
          <div style="background:#B3122B;color:#fff;padding:16px 20px"><b style="font-size:17px">TÜRK KIZILAY</b><br>Adana Çukurova Şubesi · Çukurova Gönüllü</div>
          <div style="padding:22px 20px;color:#1F1A1B">{icerik}</div>
          <div style="padding:10px 20px;background:#F5F3F1;color:#6E6466;font-size:12px">kizilaycukurovagonullu.com.tr · Ay Yazılım</div>
        </div>
        """;

    private async Task<bool> GonderAsync(string alici, string konu, string html)
    {
        if (!Hazir) return false;
        try
        {
            using var smtp = new SmtpClient(Sunucu!, Port) { EnableSsl = true, Credentials = new NetworkCredential(Kullanici, Sifre), Timeout = 15000 };
            using var m = new MailMessage(new MailAddress(Kullanici!, "Kızılay Çukurova Gönüllü"), new MailAddress(alici))
            {
                Subject = konu, Body = html, IsBodyHtml = true, SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8,
            };
            await smtp.SendMailAsync(m);
            return true;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "E-posta gönderilemedi: {Alici}", Maskele(alici));
            return false;
        }
    }

    /// <summary>6 haneli kod e-postası. tur: giriş doğrulaması, şifre yenileme veya başvuru e-posta doğrulaması.</summary>
    public Task<bool> KodGonderAsync(string alici, string adSoyad, string kod, bool sifreSifirlama = false, bool basvuru = false)
    {
        var (baslik, konu, not) = basvuru
            ? ("Gönüllü başvurunuz için e-posta doğrulama kodunuz:", $"Başvuru doğrulama kodunuz: {kod}", "Kızılay Çukurova gönüllü başvurusunu siz yapmadıysanız bu e-postayı dikkate almayın.")
            : sifreSifirlama
            ? ("Şifre yenileme kodunuz:", $"Şifre yenileme kodunuz: {kod}", "Şifre yenilemeyi siz istemediyseniz bu e-postayı dikkate almayın; şifreniz değişmez.")
            : ("Giriş doğrulama kodunuz:", $"Giriş kodunuz: {kod}", "Bu girişi siz yapmadıysanız kodu kimseyle paylaşmayın ve şifrenizi değiştirin.");
        return GonderAsync(alici, konu, Kabuk($"""
            <p>Merhaba {WebUtility.HtmlEncode(adSoyad)},</p>
            <p>{baslik}</p>
            <p style="font-size:34px;font-weight:800;letter-spacing:8px;color:#B3122B;margin:8px 0">{kod}</p>
            <p style="color:#6E6466;font-size:13px">Kod 5 dakika geçerlidir. {not}</p>
            """));
    }

    /// <summary>Otomatik onaylanan gönüllüye hesap bilgileri (ilk girişte şifre değiştirilir, girişte ayrıca e-posta kodu istenir).</summary>
    public Task<bool> HesapBilgisiGonderAsync(string alici, string adSoyad, string kullaniciAdi, string geciciSifre, string? kartNo, string site) =>
        GonderAsync(alici, "Aramıza hoş geldin! Çukurova Gönüllü hesabın hazır", Kabuk($"""
            <p>Merhaba {WebUtility.HtmlEncode(adSoyad)},</p>
            <p>🩸 <b>İyi ki varsın KAN dostum, seninle tamamlandık!</b> Gönüllü başvurun onaylandı.</p>
            <table style="border-collapse:collapse;margin:10px 0;font-size:15px">
              <tr><td style="padding:4px 12px 4px 0;color:#6E6466">Kullanıcı adı</td><td><b>{WebUtility.HtmlEncode(kullaniciAdi)}</b></td></tr>
              <tr><td style="padding:4px 12px 4px 0;color:#6E6466">Geçici şifre</td><td><b style="font-family:Consolas,monospace;font-size:17px">{WebUtility.HtmlEncode(geciciSifre)}</b></td></tr>
              {(kartNo is null ? "" : $"<tr><td style=\"padding:4px 12px 4px 0;color:#6E6466\">Gönüllü kart no</td><td><b>{WebUtility.HtmlEncode(kartNo)}</b></td></tr>")}
            </table>
            <p><b>Uygulamayı indir:</b><br>
              Android: <a href="https://github.com/auakkus1984-star/cukurova-gonullu/releases/download/apk/CukurovaGonullu.apk">Çukurova Gönüllü APK</a><br>
              iPhone: <a href="{site}/uygulama/">{site}/uygulama</a> (Safari → Paylaş → Ana Ekrana Ekle)</p>
            <p style="color:#6E6466;font-size:13px">İlk girişte şifreni değiştirmen istenecek. Girişte bu adrese ayrıca doğrulama kodu gelir. Şifreni kimseyle paylaşma.</p>
            """));

    /// <summary>Yönetime kısa bilgi e-postası.</summary>
    public Task<bool> BilgiGonderAsync(string alici, string konu, string icerikHtml) => GonderAsync(alici, konu, Kabuk(icerikHtml));
        catch (Exception ex)
        {
            log.LogError(ex, "Doğrulama e-postası gönderilemedi: {Alici}", Maskele(alici));
            return false;
        }
    }
}
