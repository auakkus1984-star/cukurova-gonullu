using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class KullaniciSayfasi : UserControl, IYenilenebilir
{
    public KullaniciSayfasi() => InitializeComponent();

    public async Task YenileAsync()
    {
        var liste = await ApiIstemci.Ornek.KullanicilarAsync();
        Tablo.ItemsSource = liste;
        SayiYazisi.Text = $"{liste.Count(k => k.Aktif)} aktif · {liste.Count(k => k.Rol == "SahaPersoneli" && k.Aktif)} saha personeli";
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new KullaniciPenceresi(null) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not KullaniciBilgi k) { Ui.Bilgi("Önce listeden bir kullanıcı seçin."); return; }
        var d = new KullaniciPenceresi(k) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);

    private async void SifreSifirla_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not KullaniciBilgi k) { Ui.Bilgi("Önce listeden bir kullanıcı seçin."); return; }
        if (!Ui.Onay($"{k.AdSoyad} için yeni geçici şifre oluşturulsun mu? Eski şifresi geçersiz olacak.")) return;
        await Ui.Calistir(sender as Button, async () =>
        {
            var c = await ApiIstemci.Ornek.SifreSifirlaAsync(k.Id);
            var sifre = c.GetProperty("geciciSifre").GetString();
            var metin = $"Kullanıcı adı: {k.KullaniciAdi}\nGeçici şifre: {sifre}";
            try { Clipboard.SetText(metin); } catch { }
            Ui.Bilgi($"{metin}\n\nPanoya kopyalandı. İlk girişte kendi şifresini belirleyecek.");
        });
    }

    private async Task Yenile()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
