using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Pages;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Views;

/// <summary>Sayfalar menüden açılınca kendini yeniler.</summary>
public interface IYenilenebilir
{
    Task YenileAsync();
}

public partial class AnaPencere : Window
{
    private readonly Dictionary<string, UserControl> _sayfalar = new();
    private bool _cikisYapiliyor;

    public AnaPencere()
    {
        InitializeComponent();
        var ben = ApiIstemci.Ornek.Ben!;
        KullaniciAdYazisi.Text = ben.AdSoyad;
        KullaniciRolYazisi.Text = ben.RolUnvanMetni;

        // Role göre menü
        MenuKullanici.Visibility = ben.YoneticiMi ? Visibility.Visible : Visibility.Collapsed;
        var gy = ben.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
        MenuHane.Visibility = gy;
        MenuToplanti.Visibility = gy;
        MenuUye.Visibility = gy;
        MenuYazi.Visibility = gy;
        MenuEvrak.Visibility = gy;
        MenuMuhasebe.Visibility = ben.MuhasebeGorebilir ? Visibility.Visible : Visibility.Collapsed;
        MenuFaaliyet.Visibility = ben.MuhasebeGorebilir ? Visibility.Visible : Visibility.Collapsed;
        MenuSaat.Visibility = ben.SaymanMi ? Visibility.Collapsed : Visibility.Visible;
        MenuDenetim.Visibility = ben.YoneticiMi ? Visibility.Visible : Visibility.Collapsed;
        if (ben.SaymanMi)
        {
            // Sayman yalnızca pano, muhasebe ve şeffaflık raporunu görür
            foreach (var m in new[] { MenuGonullu, MenuGorev, MenuDepo, MenuCagri, MenuBagisci }) m.Visibility = Visibility.Collapsed;
        }

        Loaded += async (_, _) =>
        {
            MenuPano.IsChecked = true;
            await Ui.AvatarGosterAsync(Avatar, AvatarHarf, ApiIstemci.Ornek.Ben!);
        };
        Closed += (_, _) =>
        {
            if (!_cikisYapiliyor) Application.Current.Shutdown();
        };
    }

    /// <summary>Başka bir sayfadan menüye geçiş (ör. panodaki "İncele").</summary>
    public void Git(string sayfa)
    {
        var r = sayfa switch
        {
            "Gonullu" => MenuGonullu, "Gorev" => MenuGorev, "Depo" => MenuDepo, "Hane" => MenuHane,
            "Cagri" => MenuCagri, "Bagisci" => MenuBagisci, "Rapor" => MenuRapor, _ => MenuPano
        };
        if (r.IsChecked == true) _ = Yenile(sayfa); else r.IsChecked = true;
    }

    public void BasvuruRozetiniAyarla(int sayi)
    {
        BasvuruRozeti.Visibility = sayi > 0 ? Visibility.Visible : Visibility.Collapsed;
        BasvuruSayisi.Text = sayi.ToString();
    }

    private async void Menu_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: string ad }) return;
        if (!_sayfalar.TryGetValue(ad, out var sayfa))
        {
            sayfa = ad switch
            {
                "Gonullu" => new GonulluSayfasi(),
                "Gorev" => new GorevSayfasi(),
                "Depo" => new DepoSayfasi(),
                "Hane" => new HaneSayfasi(),
                "Kullanici" => new KullaniciSayfasi(),
                "Cagri" => new CagriSayfasi(),
                "Bagisci" => new BagisciSayfasi(),
                "Rapor" => new RaporSayfasi(),
                "Toplanti" => new ToplantiSayfasi(),
                "Uye" => new UyeSayfasi(),
                "Yazi" => new YaziSayfasi(),
                "Evrak" => new EvrakSayfasi(),
                "Muhasebe" => new MuhasebeSayfasi(),
                "Saat" => new GonulluSaatiSayfasi(),
                "Faaliyet" => new FaaliyetRaporuSayfasi(),
                "Denetim" => new DenetimSayfasi(),
                _ => new PanoSayfasi(this),
            };
            _sayfalar[ad] = sayfa;
        }
        Icerik.Content = sayfa;
        await Yenile(ad);
    }

    private async Task Yenile(string ad)
    {
        if (_sayfalar.TryGetValue(ad, out var s) && s is IYenilenebilir y)
        {
            try { await y.YenileAsync(); }
            catch (Exception ex) { Ui.Hata(ex); }
        }
    }

    private void Avatar_Click(object sender, MouseButtonEventArgs e)
    {
        var ben = ApiIstemci.Ornek.Ben!;
        var menu = new ContextMenu { PlacementTarget = AvatarKutu };
        var ekle = new MenuItem { Header = ben.FotoVar ? "Fotoğrafımı değiştir…" : "Fotoğraf ekle…" };
        ekle.Click += async (_, _) =>
        {
            var jpeg = Ui.FotoSec();
            if (jpeg is null) return;
            try
            {
                await ApiIstemci.Ornek.FotoYukleAsync(null, jpeg);
                await Ui.AvatarGosterAsync(Avatar, AvatarHarf, ApiIstemci.Ornek.Ben!);
            }
            catch (Exception ex) { Ui.Hata(ex); }
        };
        menu.Items.Add(ekle);
        var ep = new MenuItem { Header = string.IsNullOrEmpty(ben.Eposta) ? "E-posta adresimi ekle…" : $"E-posta adresim ({ben.Eposta})…" };
        ep.Click += async (_, _) =>
        {
            var d = new Dialogs.MetinDiyalogu("E-posta adresim", "E-posta", ben.Eposta,
                "Girişte güvenlik kodu bu adrese gönderilir.", zorunlu: true) { Owner = this };
            if (d.ShowDialog() != true) return;
            try { await ApiIstemci.Ornek.EpostamiKaydetAsync(d.Deger); Ui.Bilgi("E-posta adresiniz kaydedildi."); }
            catch (Exception ex) { Ui.Hata(ex); }
        };
        menu.Items.Add(ep);
        if (ben.FotoVar)
        {
            var sil = new MenuItem { Header = "Fotoğrafımı kaldır" };
            sil.Click += async (_, _) =>
            {
                try
                {
                    await ApiIstemci.Ornek.FotoSilAsync(null);
                    await Ui.AvatarGosterAsync(Avatar, AvatarHarf, ApiIstemci.Ornek.Ben!);
                }
                catch (Exception ex) { Ui.Hata(ex); }
            };
            menu.Items.Add(sil);
        }
        menu.IsOpen = true;
    }

    private void SifreDegistir_Click(object sender, RoutedEventArgs e) =>
        new SifreDegistirPenceresi(zorunlu: false) { Owner = this }.ShowDialog();

    private void Cikis_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Onay("Oturumu kapatmak istiyor musunuz?")) return;
        _cikisYapiliyor = true;
        foreach (var s in _sayfalar.Values.OfType<IDisposable>()) s.Dispose();
        ApiIstemci.Ornek.Cikis();
        Close();
        ((App)Application.Current).OturumAc();
    }
}
