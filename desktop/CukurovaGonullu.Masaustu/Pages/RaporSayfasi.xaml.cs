using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class RaporSayfasi : UserControl, IYenilenebilir
{
    private AylikRapor? _rapor;
    private readonly bool _hazir;

    public RaporSayfasi()
    {
        InitializeComponent();
        var simdi = DateTime.Now;
        Ay.ItemsSource = Enumerable.Range(1, 12).Select(a => new KeyValuePair<int, string>(a, Ui.Tr.DateTimeFormat.GetMonthName(a))).ToList();
        Ay.DisplayMemberPath = "Value";
        Ay.SelectedIndex = simdi.Month - 1;
        Yil.ItemsSource = Enumerable.Range(2026, Math.Max(1, simdi.Year - 2026 + 1)).Reverse().ToList();
        Yil.SelectedItem = simdi.Year;
        if (Yil.SelectedItem is null) Yil.SelectedIndex = 0;
        _hazir = true;
    }

    public async Task YenileAsync()
    {
        if (Ay.SelectedItem is not KeyValuePair<int, string> ay || Yil.SelectedItem is not int yil) return;
        var r = await ApiIstemci.Ornek.AylikRaporAsync(yil, ay.Key);
        _rapor = r;
        DonemYazisi.Text = r.Donem;
        Kartlar.ItemsSource = SeffaflikRaporu.Kartlar(r);
        UrunListe.ItemsSource = r.Urunler;
        UrunBos.Visibility = r.Urunler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        MahalleListe.ItemsSource = r.Mahalleler;
    }

    private async void Donem_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_hazir) return;
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Yazdir_Click(object sender, RoutedEventArgs e)
    {
        if (_rapor is null) return;
        try { SeffaflikRaporu.Yazdir(_rapor); }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}
