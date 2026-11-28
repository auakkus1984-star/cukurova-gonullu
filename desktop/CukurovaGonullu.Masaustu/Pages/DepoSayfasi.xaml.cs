using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class DepoSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private List<Urun> _hepsi = new();

    public DepoSayfasi()
    {
        InitializeComponent();
        // Depo yetkisi: Admin, Başkan, Sekreter, Depo sorumlusu (masaüstüne giren herkes)
    }

    public async Task YenileAsync()
    {
        var seciliId = (Tablo.SelectedItem as Urun)?.Id;
        _hepsi = await _api.UrunlerAsync(SadeceKritik.IsChecked == true);
        Filtrele();
        if (seciliId is not null) Tablo.SelectedItem = (Tablo.ItemsSource as List<Urun>)?.FirstOrDefault(u => u.Id == seciliId);
    }

    private void Filtrele()
    {
        var a = Arama.Text.Trim();
        var liste = string.IsNullOrEmpty(a)
            ? _hepsi
            : _hepsi.Where(u => u.Ad.Contains(a, StringComparison.CurrentCultureIgnoreCase) || u.Barkod == a).ToList();
        Tablo.ItemsSource = liste;
        SayiYazisi.Text = $"{liste.Count} ürün · {liste.Count(u => u.KritikMi)} kritik";
    }

    private void Arama_Changed(object sender, TextChangedEventArgs e) => Filtrele();

    // Barkod okuyucu metni yazıp Enter'a basar: eşleşen ürünü seç
    private void Arama_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var u = _hepsi.FirstOrDefault(x => x.Barkod == Arama.Text.Trim());
        if (u is null) return;
        Tablo.SelectedItem = u;
        Tablo.ScrollIntoView(u);
    }

    private async void Kritik_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not Urun u)
        {
            HareketBaslik.Text = "Stok hareketleri";
            HareketAlt.Text = "Hareketleri görmek için bir ürün seçin.";
            HareketListe.ItemsSource = null;
            return;
        }
        HareketBaslik.Text = u.Ad;
        HareketAlt.Text = $"Depoda {u.StokMetni} · kritik seviye {u.KritikMetni}";
        try { HareketListe.ItemsSource = await _api.HareketlerAsync(u.Id); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new UrunPenceresi(null) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Urun u) { Ui.Bilgi("Önce listeden bir ürün seçin."); return; }
        var d = new UrunPenceresi(u) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);

    private async void Hareket_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Urun u) { Ui.Bilgi("Önce listeden bir ürün seçin."); return; }
        var tip = (string)((Button)sender).Tag;
        var d = new StokHareketPenceresi(u, tip) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private async Task Yenile()
    {
        try
        {
            await YenileAsync();
            if (Tablo.SelectedItem is Urun u) HareketListe.ItemsSource = await _api.HareketlerAsync(u.Id);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}
