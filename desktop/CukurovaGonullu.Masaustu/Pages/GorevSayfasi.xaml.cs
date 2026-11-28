using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class GorevSayfasi : UserControl, IYenilenebilir
{
    private readonly bool _hazir;

    public GorevSayfasi()
    {
        InitializeComponent();
        YeniButonu.Visibility = ApiIstemci.Ornek.Ben!.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
        _hazir = true;
    }

    public async Task YenileAsync()
    {
        var durum = (DurumFiltresi.SelectedItem as ComboBoxItem)?.Tag as string;
        DateOnly? tarih = TarihSecici.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null;
        var liste = await ApiIstemci.Ornek.GorevlerAsync(string.IsNullOrEmpty(durum) ? null : durum, tarih);
        Tablo.ItemsSource = liste;
        BosYazisi.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SayiYazisi.Text = $"{liste.Count} görev";
    }

    private async void Filtre_Changed(object sender, EventArgs e)
    {
        if (!_hazir) return;
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private void TarihTemizle_Click(object sender, RoutedEventArgs e) => TarihSecici.SelectedDate = null;

    private void Yenile_Click(object sender, RoutedEventArgs e) => Filtre_Changed(sender, e);

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new GorevOlusturPenceresi { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true)
        {
            try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
        }
    }

    private async void Tablo_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Tablo.SelectedItem is not GorevSatiri g) return;
        var d = new GorevDetayPenceresi(g.Id) { Owner = Window.GetWindow(this) };
        d.ShowDialog();
        if (d.Degisti)
        {
            try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
        }
    }
}
