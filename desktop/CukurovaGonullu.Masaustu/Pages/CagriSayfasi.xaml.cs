using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class CagriSayfasi : UserControl, IYenilenebilir, IDisposable
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly DispatcherTimer _zamanlayici = new() { Interval = TimeSpan.FromSeconds(15) };
    private CagriDetay? _detay;
    private bool _yukleniyor;

    public CagriSayfasi()
    {
        InitializeComponent();
        YeniButonlar.Visibility = _api.Ben!.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
        _zamanlayici.Tick += async (_, _) => await SessizYenile();
        Loaded += (_, _) => _zamanlayici.Start();
        Unloaded += (_, _) => _zamanlayici.Stop();
    }

    public async Task YenileAsync()
    {
        var secili = (Tablo.SelectedItem as CagriOzet)?.Id;
        var liste = await _api.CagrilarAsync();
        Tablo.ItemsSource = liste;
        BosYazisi.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var hedef = liste.FirstOrDefault(c => c.Id == secili) ?? liste.FirstOrDefault(c => c.Durum == "Acik");
        if (hedef is not null) Tablo.SelectedItem = hedef;
    }

    private async Task SessizYenile()
    {
        if (_yukleniyor || _detay is null) return;
        _yukleniyor = true;
        try
        {
            DetayGoster(await _api.CagriAsync(_detay.Cagri.Id));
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

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not CagriOzet c) return;
        try { DetayGoster(await _api.CagriAsync(c.Id)); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void DetayGoster(CagriDetay d)
    {
        _detay = d;
        var c = d.Cagri;
        SecimYok.Visibility = Visibility.Collapsed;
        Detay.Visibility = Visibility.Visible;
        DTip.Text = c.TipMetni.ToUpper(Ui.Tr);
        DRozet.Tag = c.Durum;
        DDurum.Text = c.DurumMetni;
        DBaslik.Text = c.Baslik;
        DYer.Text = string.IsNullOrWhiteSpace(c.Yer) ? "" : (c.KanMi ? "Hastane: " : "Toplanma noktası: ") + c.Yer;
        DAciklama.Text = c.Aciklama ?? "";
        DUygun.Text = c.KanMi ? $"Bağış yapabilecek kan grupları: {string.Join(", ", c.UygunKanGruplari)}" : "Tüm aktif gönüllülere gönderildi.";
        DUygun.Foreground = Ui.Renk("#3F3B38");

        var y = d.Yanitlar;
        SGeliyor.Text = y.Count(x => x.Durum is "Geliyorum" or "Yolda").ToString();
        SVardi.Text = y.Count(x => x.Durum == "Vardim").ToString();
        SGelemiyor.Text = y.Count(x => x.Durum == "Gelemiyorum").ToString();
        SHedef.Text = c.HedefSayisi.ToString();
        YanitTablo.ItemsSource = y;

        var acik = c.Durum == "Acik";
        KapatButonu.Visibility = acik && _api.Ben!.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
        CanliYazisi.Visibility = acik ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var tip = (string)((Button)sender).Tag;
        var d = new CagriPenceresi(tip) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true) return;
        try
        {
            await YenileAsync();
            if (Tablo.ItemsSource is List<CagriOzet> l && l.FirstOrDefault(x => x.Id == d.AcilanId) is { } yeni) Tablo.SelectedItem = yeni;
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Kopyala_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null) return;
        var gelenler = _detay.Yanitlar.Where(x => x.Durum != "Gelemiyorum")
            .Select(x => $"{x.AdSoyad}\t{x.KanGrubu}\t{x.Telefon}\t{x.DurumMetni}\t{x.SaatMetni}");
        try
        {
            Clipboard.SetText($"{_detay.Cagri.Baslik}\n" + string.Join("\n", gelenler));
            Ui.Bilgi("Gelenlerin listesi panoya kopyalandı (Excel'e yapıştırılabilir).");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Kapat_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null || !Ui.Onay("Çağrı kapatılsın mı? Gönüllüler artık yanıt veremez.")) return;
        await Ui.Calistir(KapatButonu, async () =>
        {
            await _api.CagriKapatAsync(_detay.Cagri.Id);
            await YenileAsync();
            DetayGoster(await _api.CagriAsync(_detay.Cagri.Id));
        });
    }

    public void Dispose() => _zamanlayici.Stop();
}
