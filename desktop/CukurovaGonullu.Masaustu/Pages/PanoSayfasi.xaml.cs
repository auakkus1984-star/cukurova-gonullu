using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class PanoSayfasi : UserControl, IYenilenebilir, IDisposable
{
    private readonly AnaPencere _ana;
    private readonly DispatcherTimer _zamanlayici = new() { Interval = TimeSpan.FromSeconds(15) };
    private bool _yukleniyor;

    public PanoSayfasi(AnaPencere ana)
    {
        InitializeComponent();
        _ana = ana;
        var ben = ApiIstemci.Ornek.Ben!;
        var saat = DateTime.Now.Hour;
        var selam = saat < 12 ? "Hayırlı sabahlar" : saat < 18 ? "İyi günler" : "İyi akşamlar";
        var hitap = ben.Rol == "Baskan" ? "Başkanım" : ben.AdSoyad.Split(' ')[0];
        Selam.Text = $"{selam}, {hitap}";
        YeniGorevButonu.Visibility = ben.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
        AcilButonu.Visibility = ben.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;

        _zamanlayici.Tick += async (_, _) => await SessizYenile();
        Loaded += (_, _) => _zamanlayici.Start();
        Unloaded += (_, _) => _zamanlayici.Stop();
    }

    public async Task YenileAsync()
    {
        TarihYazisi.Text = DateTime.Now.ToString("d MMMM yyyy dddd", Ui.Tr) + " · Şube genel durumu";
        var p = await ApiIstemci.Ornek.PanoAsync();
        Goster(p);
    }

    private async Task SessizYenile()
    {
        if (_yukleniyor) return;
        _yukleniyor = true;
        try
        {
            Goster(await ApiIstemci.Ornek.PanoAsync());
            CanliYazisi.Text = "● Canlı";
            CanliYazisi.Foreground = Ui.Renk("#1F7A4D");
        }
        catch
        {
            CanliYazisi.Text = "● Bağlantı yok";
            CanliYazisi.Foreground = Ui.Renk("#B3122B");
        }
        finally { _yukleniyor = false; }
    }

    private void Goster(PanoVerisi p)
    {
        var o = p.Ozet;
        KpiGonullu.Text = o.AktifGonullu.ToString();
        KpiGonulluNot.Text = o.AyBasindanBeriGonullu > 0 ? $"+{o.AyBasindanBeriGonullu} bu ay" : "";
        KpiGorev.Text = o.BugunGorev.ToString();
        KpiGorevNot.Text = $"{o.BugunTamamlanan} tamamlandı";
        KpiTeslimat.Text = o.BuAyTeslimat.ToString();
        KpiStok.Text = o.KritikStok.ToString();
        KpiStokNot.Text = o.KritikStok > 0 ? "Ürün azaldı" : "Stok yeterli";

        var secili = (CanliTablo.SelectedItem as PanoGorev)?.Id;
        CanliTablo.ItemsSource = p.CanliGorevler;
        CanliTablo.SelectedItem = p.CanliGorevler.FirstOrDefault(g => g.Id == secili);
        CanliBos.Visibility = p.CanliGorevler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        SonListe.ItemsSource = p.SonTamamlananlar;
        StokListe.ItemsSource = p.KritikUrunler;
        StokBos.Visibility = p.KritikUrunler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BasvuruListe.ItemsSource = p.BekleyenBasvurular;
        BasvuruBos.Visibility = p.BekleyenBasvurular.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BasvuruSayisi.Text = o.BekleyenBasvuru.ToString();
        BasvuruRozet.Visibility = o.BekleyenBasvuru > 0 ? Visibility.Visible : Visibility.Collapsed;
        _ana.BasvuruRozetiniAyarla(o.BekleyenBasvuru);
    }

    private void YeniGorev_Click(object sender, RoutedEventArgs e)
    {
        var d = new GorevOlusturPenceresi { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) _ = SessizYenile();
    }

    private void Acil_Click(object sender, RoutedEventArgs e)
    {
        var d = new CagriPenceresi("Afet") { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() == true) _ana.Git("Cagri");
    }

    private void Gorev_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CanliTablo.SelectedItem is PanoGorev g) DetayAc(g.Id);
    }

    private void SonTeslimat_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Guid id }) DetayAc(id);
    }

    private void DetayAc(Guid id)
    {
        new GorevDetayPenceresi(id) { Owner = Window.GetWindow(this) }.ShowDialog();
        _ = SessizYenile();
    }

    private void Incele_Click(object sender, RoutedEventArgs e) => _ana.Git("Gonullu");

    public void Dispose() => _zamanlayici.Stop();
}
