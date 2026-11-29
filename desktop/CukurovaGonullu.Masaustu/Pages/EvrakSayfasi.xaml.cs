using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class EvrakSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private bool _hazir;
    private List<EvrakOzet> _liste = new();

    public EvrakSayfasi()
    {
        InitializeComponent();
        var buYil = DateTime.Now.Year;
        YilSecici.ItemsSource = new[] { "Tüm yıllar" }.Concat(Enumerable.Range(0, 6).Select(i => (buYil - i).ToString())).ToList();
        YilSecici.SelectedIndex = 1;
        _hazir = true;
    }

    private static string Secim(ComboBox c) => (c.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
    private int? SeciliYil => YilSecici.SelectedIndex > 0 ? int.Parse((string)YilSecici.SelectedItem) : null;

    public async Task YenileAsync()
    {
        _liste = await _api.EvraklarAsync(Secim(YonSecici), SeciliYil, Secim(DurumSecici), Arama.Text,
            Bana.IsChecked == true, Geciken.IsChecked == true);
        Tablo.ItemsSource = _liste;
        BosYazisi.Visibility = _liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        try
        {
            var s = await _api.EvrakSayilariAsync();
            var parca = new List<string>();
            if (s.Geciken > 0) parca.Add($"⚠ {s.Geciken} evrakın cevap süresi geçti");
            if (s.SuresiYaklasan > 0) parca.Add($"{s.SuresiYaklasan} evrakın süresi 3 gün içinde doluyor");
            if (s.BanaHavale > 0) parca.Add($"size havale edilen {s.BanaHavale} evrak var");
            UyariYazisi.Text = string.Join("  ·  ", parca);
            UyariSeridi.Visibility = parca.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { UyariSeridi.Visibility = Visibility.Collapsed; }
    }

    private async void Suzgec_Changed(object sender, RoutedEventArgs e)
    {
        if (!_hazir) return;
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Arama_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Suzgec_Changed(sender, e);
    }

    private async Task AcAsync(Window w)
    {
        w.Owner = Window.GetWindow(this);
        w.ShowDialog();
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void YeniGelen_Click(object sender, RoutedEventArgs e) => await AcAsync(new EvrakPenceresi("Gelen"));
    private async void YeniGiden_Click(object sender, RoutedEventArgs e) => await AcAsync(new EvrakPenceresi("Giden"));

    private async void Tablo_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Tablo.SelectedItem is EvrakOzet x) await AcAsync(new EvrakPenceresi(x.Id));
    }

    private void Defter_Click(object sender, RoutedEventArgs e)
    {
        if (_liste.Count == 0) { Ui.Bilgi("Yazdırılacak kayıt yok. Süzgeçleri kontrol edin."); return; }
        var yon = Secim(YonSecici);
        var baslik = (yon == "" ? "GELEN · GİDEN" : yon == "Gelen" ? "GELEN" : "GİDEN") + " EVRAK KAYIT DEFTERİ";
        var donem = SeciliYil is { } y ? y.ToString() : "Tüm yıllar";
        EvrakDefteri.Yazdir(_liste.OrderBy(x => x.KayitTarihi).ToList(), baslik, donem);
    }
}
