using System.Windows;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class OzelGunlerPenceresi : Window
{
    public OzelGunlerPenceresi()
    {
        InitializeComponent();
        Loaded += async (_, _) => await Yenile();
    }

    private async Task Yenile()
    {
        try { Tablo.ItemsSource = await ApiIstemci.Ornek.OzelGunlerAsync(); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        if (new OzelGunPenceresi(null) { Owner = this }.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not OzelGunSatiri s) { Ui.Bilgi("Önce listeden bir özel gün seçin."); return; }
        if (new OzelGunPenceresi(s.Gun) { Owner = this }.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);
}
