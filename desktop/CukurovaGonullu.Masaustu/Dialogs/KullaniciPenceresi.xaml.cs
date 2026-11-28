using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class KullaniciPenceresi : Window
{
    private readonly KullaniciBilgi? _mevcut;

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
            Sec(Rol, mevcut.Rol);
            Sec(Tip, mevcut.PersonelTipi);
            Aktif.IsChecked = mevcut.Aktif;
            if (mevcut.KanGrubu is not null) KanGrubu.SelectedItem = mevcut.KanGrubu;
        }
        else Aktif.Visibility = Visibility.Collapsed;
        if (mevcut is { OnayBekliyor: true })
        {
            Aktif.IsChecked = false;
            Aktif.Content = "Kaydı onayla ve hesabı aç";
        }
        Loaded += (_, _) => (mevcut is null ? KullaniciAdi : AdSoyad).Focus();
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
        var kanGrubu = KanGrubu.SelectedIndex > 0 ? (string)KanGrubu.SelectedItem : null;
        await Ui.Calistir(KaydetButonu, async () =>
        {
            if (_mevcut is null)
            {
                var c = await ApiIstemci.Ornek.KullaniciOlusturAsync(new
                {
                    kullaniciAdi = KullaniciAdi.Text.Trim(), adSoyad = AdSoyad.Text.Trim(), telefon,
                    rol = Deger(Rol), personelTipi = Deger(Tip), kanGrubu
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
                    adSoyad = AdSoyad.Text.Trim(), telefon, rol = Deger(Rol), personelTipi = Deger(Tip), aktif = Aktif.IsChecked == true, kanGrubu
                });
            }
            DialogResult = true;
        });
    }
}
