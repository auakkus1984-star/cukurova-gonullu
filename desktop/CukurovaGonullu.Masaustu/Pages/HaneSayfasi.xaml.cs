using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class HaneSayfasi : UserControl, IYenilenebilir
{
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromMilliseconds(350) };

    public HaneSayfasi()
    {
        InitializeComponent();
        _gecikme.Tick += async (_, _) =>
        {
            _gecikme.Stop();
            try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
        };
    }

    public async Task YenileAsync()
    {
        var liste = await ApiIstemci.Ornek.HanelerAsync(Arama.Text);
        Tablo.ItemsSource = liste;
        SayiYazisi.Text = liste.Count >= 200 ? "İlk 200 kayıt gösteriliyor; aramayı daraltın." : $"{liste.Count} hane";
    }

    private void Arama_Changed(object sender, TextChangedEventArgs e)
    {
        _gecikme.Stop();
        _gecikme.Start();
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new HanePenceresi(null) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Hane h) { Ui.Bilgi("Önce listeden bir hane seçin."); return; }
        var d = new HanePenceresi(h) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) await Yenile();
    }

    private void Tablo_DoubleClick(object sender, MouseButtonEventArgs e) => Duzenle_Click(sender, e);

    private void GorevVer_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not Hane h) { Ui.Bilgi("Önce listeden bir hane seçin."); return; }
        new GorevOlusturPenceresi(h) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private async Task Yenile()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
