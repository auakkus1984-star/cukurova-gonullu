using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Views;

public partial class KayitPenceresi : Window
{
    public record UnvanSecenegi(string Ad, string Rol);

    private static readonly UnvanSecenegi[] Unvanlar =
    [
        new("Şube Başkanı", "Baskan"),
        new("Başkan Yardımcısı", "Baskan"),
        new("Sekreter", "Sekreter"),
        new("Yönetim Kurulu Üyesi", "Sekreter"),
        new("Depo Sorumlusu", "DepoSorumlusu"),
        new("Sayman", "Sayman"),
        new("Gönüllü / saha personeli", "SahaPersoneli"),
    ];

    private readonly bool _ilkKurulum;
    private bool _kullaniciAdiElle;

    /// <summary>Kayıt sonrası oturum açıldıysa true (yalnızca ilk kurulumda).</summary>
    public bool OturumAcildi { get; private set; }
    public string KayitliKullaniciAdi => KullaniciAdi.Text.Trim().ToLowerInvariant();

    public KayitPenceresi(bool ilkKurulum)
    {
        InitializeComponent();
        _ilkKurulum = ilkKurulum;
        Unvan.ItemsSource = Unvanlar;
        Unvan.SelectedIndex = 0;
        if (ilkKurulum)
        {
            BaslikYazisi.Text = "Yönetici hesabını oluşturun";
            AltYazi.Text = "Sistemde henüz kimse yok. Oluşturacağınız hesap yönetici olur; diğer herkesi siz onaylarsınız.";
            KurulumKutusu.Visibility = Visibility.Visible;
            UnvanAlani.Visibility = Visibility.Collapsed;
            KayitButonu.Content = "Yöneticiyi oluştur";
        }
        Loaded += (_, _) => (ilkKurulum ? KurulumKodu : AdSoyad).Focus();
    }

    // Ad soyaddan kullanıcı adı önerisi: "Ayşe Kaya" → ayse.kaya
    private void AdSoyad_Changed(object sender, TextChangedEventArgs e)
    {
        if (_kullaniciAdiElle) return;
        var harita = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var parcalar = AdSoyad.Text.Trim().ToLower(new CultureInfo("tr-TR"))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Select(c => harita.TryGetValue(c, out var r) ? r : c).Where(char.IsAsciiLetterOrDigit).ToArray()))
            .Where(p => p.Length > 0).ToArray();
        var oneri = parcalar.Length switch { 0 => "", 1 => parcalar[0], _ => $"{parcalar[0]}.{parcalar[^1]}" };
        KullaniciAdi.TextChanged -= KullaniciAdi_Changed;
        KullaniciAdi.Text = oneri;
        KullaniciAdi.TextChanged += KullaniciAdi_Changed;
    }

    private void KullaniciAdi_Changed(object sender, TextChangedEventArgs e) => _kullaniciAdiElle = KullaniciAdi.Text.Length > 0;

    private async void Kayit_Click(object sender, RoutedEventArgs e)
    {
        HataYazisi.Visibility = Visibility.Collapsed;
        string? hata = null;
        if (_ilkKurulum && KurulumKodu.Text.Trim().Length != 6) hata = "Sunucu kaydındaki 6 haneli kurulum kodunu girin.";
        else if (AdSoyad.Text.Trim().Length < 5) hata = "Ad soyadınızı yazın.";
        else if (KayitliKullaniciAdi.Length < 3) hata = "Kullanıcı adı en az 3 karakter olmalı (ör. ayse.kaya).";
        else if (Sifre.Password.Length < 8) hata = "Şifre en az 8 karakter olmalı.";
        else if (Sifre.Password != SifreTekrar.Password) hata = "Şifreler birbiriyle aynı değil.";
        else if (Kvkk.IsChecked != true) hata = "Devam etmek için KVKK onay kutusunu işaretleyin.";
        if (hata is not null)
        {
            HataYazisi.Text = hata;
            HataYazisi.Visibility = Visibility.Visible;
            return;
        }

        var secim = (UnvanSecenegi)Unvan.SelectedItem;
        var govde = new
        {
            adSoyad = AdSoyad.Text.Trim(), kullaniciAdi = KayitliKullaniciAdi,
            telefon = string.IsNullOrWhiteSpace(Telefon.Text) ? null : Telefon.Text.Trim(),
            eposta = string.IsNullOrWhiteSpace(Eposta.Text) ? null : Eposta.Text.Trim(),
            unvan = _ilkKurulum ? "Sistem Yöneticisi" : secim.Ad,
            istenenRol = _ilkKurulum ? "Admin" : secim.Rol,
            sifre = Sifre.Password,
            kurulumKodu = _ilkKurulum ? KurulumKodu.Text.Trim() : null,
        };

        KayitButonu.IsEnabled = false;
        try
        {
            var (oturum, mesaj) = await ApiIstemci.Ornek.KayitAsync(govde, KayitliKullaniciAdi);
            OturumAcildi = oturum;
            Ui.Bilgi(oturum ? $"{mesaj}\n\nHoş geldiniz! Şimdi başkanı, sekreteri ve diğer çalışanları Kullanıcılar ekranından ekleyebilir veya onlara \"Kayıt olun\" demelerini söyleyebilirsiniz." : mesaj);
            DialogResult = true;
        }
        catch (ApiHatasi ex)
        {
            HataYazisi.Text = ex.Message;
            HataYazisi.Visibility = Visibility.Visible;
        }
        finally { KayitButonu.IsEnabled = true; }
    }
}
