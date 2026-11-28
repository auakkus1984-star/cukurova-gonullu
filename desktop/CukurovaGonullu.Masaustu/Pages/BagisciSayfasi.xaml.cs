using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class BagisciSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private Bagisci? _secili;
    private readonly bool _hazir;

    public BagisciSayfasi()
    {
        InitializeComponent();
        _gecikme.Tick += async (_, _) => { _gecikme.Stop(); await Yenile(); };
        _hazir = true;
    }

    public async Task YenileAsync()
    {
        var secili = _secili?.Id;
        var liste = await _api.BagiscilarAsync(Arama.Text);
        Tablo.ItemsSource = liste;
        if (secili is not null) Tablo.SelectedItem = liste.FirstOrDefault(b => b.Id == secili);
    }

    private void Arama_Changed(object sender, TextChangedEventArgs e) { _gecikme.Stop(); _gecikme.Start(); }

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not Bagisci b) return;
        _secili = b;
        await EtkiYukle();
    }

    private async void Donem_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hazir && _secili is not null) await EtkiYukle();
    }

    private async Task EtkiYukle()
    {
        if (_secili is null) return;
        var gun = int.Parse((string)((ComboBoxItem)Donem.SelectedItem).Tag);
        try
        {
            var e = await _api.BagisciEtkiAsync(_secili.Id, gun);
            SecimYok.Visibility = Visibility.Collapsed;
            Detay.Visibility = Visibility.Visible;
            DAd.Text = e.Bagisci.Ad;
            DHane.Text = e.ToplamHane.ToString();
            EtkiListe.ItemsSource = e.Etki.Count > 0 ? e.Etki : null;
            Mesaj.Text = e.Mesaj;
            WhatsappButonu.IsEnabled = !string.IsNullOrWhiteSpace(e.Bagisci.Telefon);
            EpostaButonu.IsEnabled = !string.IsNullOrWhiteSpace(e.Bagisci.Eposta);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Kopyala_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(Mesaj.Text); Ui.Bilgi("Mesaj panoya kopyalandı."); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Whatsapp_Click(object sender, RoutedEventArgs e)
    {
        var tel = new string((_secili?.Telefon ?? "").Where(char.IsDigit).ToArray());
        if (tel.StartsWith("0")) tel = "9" + tel;          // 0532… → 90532…
        else if (tel.Length == 10) tel = "90" + tel;       // 532… → 90532…
        Ac($"https://wa.me/{tel}?text={Uri.EscapeDataString(Mesaj.Text)}");
    }

    private void Eposta_Click(object sender, RoutedEventArgs e) =>
        Ac($"mailto:{_secili?.Eposta}?subject={Uri.EscapeDataString("Türk Kızılay Adana Çukurova Şubesi · Teşekkürler")}&body={Uri.EscapeDataString(Mesaj.Text)}");

    private static void Ac(string adres)
    {
        try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new BagisciPenceresi(null) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Bagisci b) { Ui.Bilgi("Önce listeden bir bağışçı seçin."); return; }
        var d = new BagisciPenceresi(b) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);

    private async Task Yenile()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
