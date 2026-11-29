using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class KullaniciPenceresi : Window
{
    private KullaniciBilgi? _mevcut;

    public KullaniciPenceresi(KullaniciBilgi? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        KanGrubu.ItemsSource = new[] { "Bilinmiyor" }.Concat(CagriPenceresi.KanGruplari).ToList();
        KanGrubu.SelectedIndex = 0;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni kullanıcı" : mevcut.AdSoyad;
        if (mevcut is not null)
        {
            KullaniciAdi.Text = mevcut.KullaniciAdi;
            KullaniciAdi.IsEnabled = false; // kullanıcı adı değiştirilemez
            AdSoyad.Text = mevcut.AdSoyad;
            Telefon.Text = mevcut.Telefon ?? "";
            Eposta.Text = mevcut.Eposta ?? "";
            Sec(Rol, mevcut.Rol);
            Sec(Tip, mevcut.PersonelTipi);
            Aktif.IsChecked = mevcut.Aktif;
            if (mevcut.KanGrubu is not null) KanGrubu.SelectedItem = mevcut.KanGrubu;
            FotoAlani.Visibility = Visibility.Visible;
            _ = FotoGosterAsync();
        }
        else Aktif.Visibility = Visibility.Collapsed;
        if (mevcut is { OnayBekliyor: true })
        {
            Aktif.IsChecked = false;
            Aktif.Content = "Kaydı onayla ve hesabı aç";
        }
        Loaded += (_, _) => (mevcut is null ? KullaniciAdi : AdSoyad).Focus();
    }

    private async Task FotoGosterAsync()
    {
        await Ui.AvatarGosterAsync(Foto, FotoHarf, _mevcut!);
        FotoEkleButonu.Content = _mevcut!.FotoVar ? "Değiştir" : "Fotoğraf ekle";
        FotoSilButonu.Visibility = _mevcut.FotoVar ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void FotoEkle_Click(object sender, RoutedEventArgs e)
    {
        var jpeg = Ui.FotoSec();
        if (jpeg is null) return;
        await Ui.Calistir(FotoEkleButonu, async () =>
        {
            _mevcut = await ApiIstemci.Ornek.FotoYukleAsync(_mevcut!.Id, jpeg);
            await FotoGosterAsync();
        });
    }

    private async void FotoSil_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Onay("Profil fotoğrafı kaldırılsın mı?")) return;
        await Ui.Calistir(FotoSilButonu, async () =>
        {
            _mevcut = await ApiIstemci.Ornek.FotoSilAsync(_mevcut!.Id);
            await FotoGosterAsync();
        });
    }

    private static void Sec(ComboBox c, string deger) =>
        c.SelectedItem = c.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == deger) ?? c.SelectedItem;

    private static string Deger(ComboBox c) => (string)((ComboBoxItem)c.SelectedItem).Tag;

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(KullaniciAdi.Text) || string.IsNullOrWhiteSpace(AdSoyad.Text))
        {
            Ui.Bilgi("Kullanıcı adı ve ad soyad zorunludur.");
            return;
        }
        var telefon = string.IsNullOrWhiteSpace(Telefon.Text) ? null : Telefon.Text.Trim();
        var eposta = Eposta.Text.Trim();
        if (eposta.Length > 0 && (!eposta.Contains('@') || !eposta.Contains('.'))) { Ui.Bilgi("E-posta adresi geçerli görünmüyor."); return; }
        var kanGrubu = KanGrubu.SelectedIndex > 0 ? (string)KanGrubu.SelectedItem : null;
        await Ui.Calistir(KaydetButonu, async () =>
        {
            if (_mevcut is null)
            {
                var c = await ApiIstemci.Ornek.KullaniciOlusturAsync(new
                {
                    kullaniciAdi = KullaniciAdi.Text.Trim(), adSoyad = AdSoyad.Text.Trim(), telefon,
                    rol = Deger(Rol), personelTipi = Deger(Tip), kanGrubu, eposta = eposta.Length > 0 ? eposta : null
                });
                var sifre = c.GetProperty("geciciSifre").GetString();
                var ad = c.GetProperty("kullanici").GetProperty("kullaniciAdi").GetString();
                var metin = $"Kullanıcı adı: {ad}\nGeçici şifre: {sifre}";
                try { Clipboard.SetText(metin); } catch { }
                Ui.Bilgi($"Kullanıcı oluşturuldu.\n\n{metin}\n\nPanoya kopyalandı. İlk girişte kendi şifresini belirleyecek.");
            }
            else
            {
                await ApiIstemci.Ornek.KullaniciGuncelleAsync(_mevcut.Id, new
                {
                    adSoyad = AdSoyad.Text.Trim(), telefon, rol = Deger(Rol), personelTipi = Deger(Tip), aktif = Aktif.IsChecked == true, kanGrubu,
                    eposta,
                });
            }
            DialogResult = true;
        });
    }
}
