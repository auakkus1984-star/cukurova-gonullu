using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Şifremi unuttum: kullanıcı adı → e-postaya kod → kod + yeni şifre. (Ay Yazılım)</summary>
public class SifreUnuttumPenceresi : Window
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly TextBox _ad = new() { FontSize = 15, MinHeight = 40, Margin = new Thickness(0, 0, 0, 14) };
    private readonly TextBox _kod = new() { FontSize = 24, FontWeight = FontWeights.Bold, MinHeight = 50, MaxLength = 6, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) };
    private readonly PasswordBox _s1 = new() { FontSize = 15, MinHeight = 40, Margin = new Thickness(0, 0, 0, 12) };
    private readonly PasswordBox _s2 = new() { FontSize = 15, MinHeight = 40, Margin = new Thickness(0, 0, 0, 16) };
    private readonly TextBlock _bilgi = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13.5, Margin = new Thickness(0, 0, 0, 14) };
    private readonly StackPanel _adim1 = new(), _adim2 = new() { Visibility = Visibility.Collapsed };
    private readonly Button _gonder, _kaydet;
    private Guid _dogrulamaId;

    public string KullaniciAdiSonuc { get; private set; } = "";

    public SifreUnuttumPenceresi(string kullaniciAdi)
    {
        Title = "Şifremi unuttum";
        Width = 440; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (Application.Current.TryFindResource("Yazi") is System.Windows.Media.FontFamily yazi) FontFamily = yazi;
        _ad.Text = kullaniciAdi;

        _gonder = Dugme("Kod gönder", "AnaButon");
        _gonder.Click += async (_, _) => await KodIsteAsync();
        _adim1.Children.Add(Metin("Kullanıcı adınızı yazın; hesabınızdaki e-posta adresine şifre yenileme kodu gönderelim.", 13.5, new Thickness(0, 0, 0, 14)));
        _adim1.Children.Add(Etiket("Kullanıcı adı"));
        _adim1.Children.Add(_ad);
        _adim1.Children.Add(_gonder);

        _kaydet = Dugme("Şifremi yenile", "AnaButon");
        _kaydet.Click += async (_, _) => await YenileAsync();
        var yeniden = new TextBlock { FontSize = 13, Margin = new Thickness(0, 12, 0, 0) };
        var link = new Hyperlink(new Run("Kodu tekrar gönder"));
        link.Click += async (_, _) =>
        {
            try { var e = await _api.KodYenidenAsync(_dogrulamaId); Ui.Bilgi($"Yeni kod {e} adresine gönderildi."); }
            catch (Exception ex) { Ui.Hata(ex); }
        };
        yeniden.Inlines.Add(link);
        _adim2.Children.Add(_bilgi);
        _adim2.Children.Add(Etiket("E-postadaki 6 haneli kod"));
        _adim2.Children.Add(_kod);
        _adim2.Children.Add(Etiket("Yeni şifre (en az 8 karakter)"));
        _adim2.Children.Add(_s1);
        _adim2.Children.Add(Etiket("Yeni şifre (tekrar)"));
        _adim2.Children.Add(_s2);
        _adim2.Children.Add(_kaydet);
        _adim2.Children.Add(yeniden);

        var kok = new StackPanel { Margin = new Thickness(26, 22, 26, 24) };
        kok.Children.Add(new TextBlock { Text = "Şifremi unuttum", FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) });
        kok.Children.Add(_adim1);
        kok.Children.Add(_adim2);
        Content = kok;
        Loaded += (_, _) => (_ad.Text.Length > 0 ? (Control)_gonder : _ad).Focus();
    }

    private static TextBlock Etiket(string t) => new() { Text = t, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
    private static TextBlock Metin(string t, double boyut, Thickness m) => new() { Text = t, FontSize = boyut, TextWrapping = TextWrapping.Wrap, Margin = m };
    private static Button Dugme(string t, string stil)
    {
        var b = new Button { Content = t, MinHeight = 44, FontSize = 14.5, IsDefault = true };
        if (Application.Current.TryFindResource(stil) is Style s) b.Style = s;
        return b;
    }

    private async Task KodIsteAsync()
    {
        var ad = _ad.Text.Trim();
        if (ad.Length == 0) { Ui.Bilgi("Kullanıcı adınızı yazın."); return; }
        await Ui.Calistir(_gonder, async () =>
        {
            var (id, eposta) = await _api.SifreUnuttumAsync(ad);
            _dogrulamaId = id;
            _bilgi.Text = $"📧 {eposta} adresine 6 haneli bir kod gönderdik. Kod 5 dakika geçerlidir. Gelen kutusunda yoksa Spam klasörüne bakın.";
            _adim1.Visibility = Visibility.Collapsed;
            _adim2.Visibility = Visibility.Visible;
            _gonder.IsDefault = false; _kaydet.IsDefault = true;
            _kod.Focus();
        });
    }

    private async Task YenileAsync()
    {
        var kod = new string(_kod.Text.Where(char.IsDigit).ToArray());
        if (kod.Length != 6) { Ui.Bilgi("E-postanıza gelen 6 haneli kodu yazın."); return; }
        if (_s1.Password.Length < 8) { Ui.Bilgi("Yeni şifre en az 8 karakter olmalı."); return; }
        if (_s1.Password != _s2.Password) { Ui.Bilgi("Şifreler aynı değil."); return; }
        await Ui.Calistir(_kaydet, async () =>
        {
            KullaniciAdiSonuc = await _api.SifreYenileAsync(_dogrulamaId, kod, _s1.Password);
            Ui.Bilgi("Şifreniz yenilendi. Yeni şifrenizle giriş yapabilirsiniz.");
            DialogResult = true;
        });
    }
}
