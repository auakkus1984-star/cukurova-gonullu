using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class UyeSayfasi : UserControl, IYenilenebilir
{
    private List<Uye> _hepsi = new();

    public UyeSayfasi() => InitializeComponent();

    public async Task YenileAsync()
    {
        _hepsi = await ApiIstemci.Ornek.UyelerAsync(ayrilanlar: Ayrilanlar.IsChecked == true);
        Filtrele();
    }

    private void Filtrele()
    {
        var a = Arama.Text.Trim();
        var liste = a.Length == 0 ? _hepsi : _hepsi.Where(u => u.AdSoyad.Contains(a, StringComparison.CurrentCultureIgnoreCase) || (u.UyeNo ?? "").Contains(a, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Tablo.ItemsSource = liste;
        SayiYazisi.Text = $"{liste.Count} üye";
    }

    private async void Ayrilanlar_Click(object sender, RoutedEventArgs e) => await Yenile();

    private void BosForm_Click(object sender, RoutedEventArgs e) => UyeFormuCiktisi.Yazdir(null, null);

    private void Arama_Changed(object sender, TextChangedEventArgs e) => Filtrele();

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        if (new UyePenceresi(null) { Owner = Window.GetWindow(this) }.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Uye u) { Ui.Bilgi("Önce listeden bir üye seçin."); return; }
        if (new UyePenceresi(u) { Owner = Window.GetWindow(this) }.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);

    private async Task Yenile()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
