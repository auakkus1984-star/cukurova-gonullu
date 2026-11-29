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
        AltYazi.Text = $"Ay Yazılım tarafından şubeye armağandır · Sürüm {Surum.Metin}";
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

    private Guid? _dogrulamaId;

    private async void Giris_Click(object sender, RoutedEventArgs e)
    {
        HataYazisi.Visibility = Visibility.Collapsed;
        if (_dogrulamaId is { } did) { await KodGonderAsync(did); return; }
        if (string.IsNullOrWhiteSpace(KullaniciAdi.Text) || Sifre.Password.Length == 0)
        {
            HataGoster("Kullanıcı adı ve şifre giriniz.");
            return;
        }

        GirisButonu.IsEnabled = false;
        GirisButonu.Content = "Giriş yapılıyor…";
        try
        {
            var sonuc = await _api.GirisAsync(KullaniciAdi.Text.Trim(), Sifre.Password);
            if (sonuc.KodGerekli)
            {
                _dogrulamaId = sonuc.DogrulamaId;
                KodBilgisi.Text = $"Güvenliğiniz için {sonuc.Eposta} adresine 6 haneli bir kod gönderdik. Kod 5 dakika geçerli. Gelen kutusunda yoksa 'Spam / Önemsiz' klasörüne bakın.";
                SifreAdimi.Visibility = Visibility.Collapsed;
                KodAdimi.Visibility = Visibility.Visible;
                Kod.Clear();
                Kod.Focus();
                return;
            }
            Bitir(sonuc.Uyari);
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
            GirisButonu.Content = _dogrulamaId is null ? "Giriş yap" : "Doğrula ve gir";
        }
    }

    private async Task KodGonderAsync(Guid did)
    {
        var kod = Kod.Text.Trim();
        if (kod.Length != 6 || !kod.All(char.IsDigit)) { HataGoster("E-postanıza gelen 6 haneli kodu yazın."); return; }
        GirisButonu.IsEnabled = false;
        try
        {
            await _api.DogrulaAsync(did, kod);
            Bitir(null);
        }
        catch (ApiHatasi ex)
        {
            HataGoster(ex.Message);
            Kod.SelectAll();
            Kod.Focus();
            if (ex.Message.Contains("tekrar giriş")) Geri_Click(this, new RoutedEventArgs());
        }
        finally { GirisButonu.IsEnabled = true; }
    }

    private void Bitir(string? uyari)
    {
        if (Hatirla.IsChecked != true)
        {
            _api.Ayarlar.SonKullaniciAdi = null;
            _api.Ayarlar.Kaydet();
        }
        BaglantiDurumu(true);
        if (!string.IsNullOrEmpty(uyari)) Ui.Bilgi(uyari);
        DialogResult = true;
    }

    private async void KodYeniden_Click(object sender, RoutedEventArgs e)
    {
        if (_dogrulamaId is not { } did) return;
        try
        {
            var eposta = await _api.KodYenidenAsync(did);
            KodBilgisi.Text = $"Yeni kod {eposta} adresine gönderildi. Önceki kod artık geçersiz.";
            HataYazisi.Visibility = Visibility.Collapsed;
        }
        catch (ApiHatasi ex) { HataGoster(ex.Message); }
    }

    private void Geri_Click(object sender, RoutedEventArgs e)
    {
        _dogrulamaId = null;
        KodAdimi.Visibility = Visibility.Collapsed;
        SifreAdimi.Visibility = Visibility.Visible;
        GirisButonu.Content = "Giriş yap";
        Sifre.Clear();
        Sifre.Focus();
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

    private void Unuttum_Click(object sender, RoutedEventArgs e)
    {
        var p = new SifreUnuttumPenceresi(KullaniciAdi.Text.Trim()) { Owner = this };
        if (p.ShowDialog() == true)
        {
            KullaniciAdi.Text = p.KullaniciAdiSonuc;
            Sifre.Clear();
            Sifre.Focus();
        }
    }
}
