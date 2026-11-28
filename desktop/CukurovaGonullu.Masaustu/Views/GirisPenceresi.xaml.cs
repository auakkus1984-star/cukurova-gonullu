using System.Windows;
using System.Windows.Media;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Views;

public partial class GirisPenceresi : Window
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;

    public GirisPenceresi(bool sunucuBagli)
    {
        InitializeComponent();
        AltYazi.Text = $"Raks&Ay Yazılım tarafından şubeye armağandır · Sürüm {Surum.Metin}";
        KullaniciAdi.Text = _api.Ayarlar.SonKullaniciAdi ?? "";
        BaglantiDurumu(sunucuBagli);
        Loaded += async (_, _) =>
        {
            if (string.IsNullOrEmpty(KullaniciAdi.Text)) KullaniciAdi.Focus(); else Sifre.Focus();
            await IlkKurulumKontrol();
        };
    }

    private void BaglantiDurumu(bool bagli)
    {
        var host = new Uri(_api.Ayarlar.Sunucu).Host;
        BaglantiNoktasi.Fill = bagli ? Ui.Renk("#1F7A4D") : Ui.Renk("#B3122B");
        BaglantiYazisi.Text = bagli ? $"Sunucu bağlı · {host}" : $"Sunucuya ulaşılamadı · {host}";
    }

    private async void Giris_Click(object sender, RoutedEventArgs e)
    {
        HataYazisi.Visibility = Visibility.Collapsed;
        if (string.IsNullOrWhiteSpace(KullaniciAdi.Text) || Sifre.Password.Length == 0)
        {
            HataGoster("Kullanıcı adı ve şifre giriniz.");
            return;
        }

        GirisButonu.IsEnabled = false;
        GirisButonu.Content = "Giriş yapılıyor…";
        try
        {
            await _api.GirisAsync(KullaniciAdi.Text.Trim(), Sifre.Password);
            if (Hatirla.IsChecked != true)
            {
                _api.Ayarlar.SonKullaniciAdi = null;
                _api.Ayarlar.Kaydet();
            }
            BaglantiDurumu(true);
            DialogResult = true;
        }
        catch (ApiHatasi ex)
        {
            HataGoster(ex.Message);
            Sifre.Clear();
            Sifre.Focus();
        }
        finally
        {
            GirisButonu.IsEnabled = true;
            GirisButonu.Content = "Giriş yap";
        }
    }

    private bool _ilkKurulum;

    private async Task IlkKurulumKontrol()
    {
        var ilk = await _api.IlkKurulumMuAsync();
        if (ilk is null) return; // sunucuya ulaşılamadı; durum yazısı zaten gösteriyor
        BaglantiDurumu(true);
        _ilkKurulum = ilk.Value;
        IlkKurulumKutusu.Visibility = _ilkKurulum ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Kayit_Click(object sender, RoutedEventArgs e)
    {
        HataYazisi.Visibility = Visibility.Collapsed;
        if (await _api.IlkKurulumMuAsync() is not bool ilk)
        {
            HataGoster($"Kayıt için sunucuya bağlanmak gerekiyor; şu an {new Uri(_api.Ayarlar.Sunucu).Host} adresine ulaşılamıyor.");
            return;
        }
        var k = new KayitPenceresi(ilk) { Owner = this };
        if (k.ShowDialog() != true) return;
        if (k.OturumAcildi)
        {
            DialogResult = true; // ilk kurulum: yönetici olarak doğrudan giriş
            return;
        }
        KullaniciAdi.Text = k.KayitliKullaniciAdi;
        Sifre.Clear();
        await IlkKurulumKontrol();
    }

    private void HataGoster(string mesaj)
    {
        HataYazisi.Text = mesaj;
        HataYazisi.Visibility = Visibility.Visible;
    }

    private async void SunucuAyari_Click(object sender, RoutedEventArgs e)
    {
        var d = new MetinDiyalogu("Sunucu ayarı", "Sunucu adresi", _api.Ayarlar.Sunucu,
            "Normalde değiştirmenize gerek yok. Varsayılan: " + Ayarlar.VarsayilanSunucu) { Owner = this };
        if (d.ShowDialog() != true || string.IsNullOrWhiteSpace(d.Deger)) return;
        try
        {
            _api.SunucuyuAyarla(d.Deger);
            _api.Ayarlar.Kaydet();
        }
        catch (UriFormatException)
        {
            HataGoster("Sunucu adresi geçersiz.");
            return;
        }
        BaglantiYazisi.Text = "Bağlantı deneniyor…";
        BaglantiDurumu(await _api.SaglikAsync());
    }
}
