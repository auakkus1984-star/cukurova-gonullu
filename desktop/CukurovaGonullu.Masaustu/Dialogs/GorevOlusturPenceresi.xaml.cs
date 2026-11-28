using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Görev formundaki bir ürün satırı.</summary>
public class KalemSatiri : INotifyPropertyChanged
{
    private string _miktar = "0";
    public required Urun Urun { get; init; }

    public string Miktar
    {
        get => _miktar;
        set { _miktar = value; Degisti(); }
    }

    public decimal Sayi => Ui.Ondalik(Miktar, out var d) && d > 0 ? d : 0;
    public string StokYazisi => $"Depoda: {Urun.StokMetni}";
    public Brush StokRengi => Urun.KritikMi ? Ui.Renk("#B3122B") : Ui.Renk("#5E5A56");

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Degisti([CallerMemberName] string? ad = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ad));
}

public partial class GorevOlusturPenceresi : Window
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly DispatcherTimer _aramaGecikme = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private List<KalemSatiri> _kalemler = new();
    private Hane? _hane;

    public GorevOlusturPenceresi(Hane? onSecim = null)
    {
        InitializeComponent();
        AltBaslik.Text = $"{_api.Ben!.RolMetni} · {_api.Ben.AdSoyad}";
        _aramaGecikme.Tick += async (_, _) => { _aramaGecikme.Stop(); await HaneAra(); };
        Loaded += async (_, _) =>
        {
            try
            {
                var urunler = await _api.UrunlerAsync();
                _kalemler = urunler.Select(u => new KalemSatiri { Urun = u }).ToList();
                foreach (var k in _kalemler) k.PropertyChanged += (_, _) => OzetGuncelle();
                UrunListesi.ItemsSource = _kalemler;

                var personel = await _api.SahaPersoneliAsync();
                PersonelListesi.ItemsSource = personel.OrderBy(p => p.AcikGorev).ThenBy(p => p.AdSoyad).ToList();
                PersonelYok.Visibility = personel.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                if (onSecim is not null)
                {
                    HaneListesi.ItemsSource = new List<Hane> { onSecim };
                    HaneListesi.SelectedIndex = 0; // Hane_Secildi çalışır, mükerrer kontrol yapılır
                }
                else await HaneAra();
                OzetGuncelle();
                HaneArama.Focus();
            }
            catch (Exception ex) { Ui.Hata(ex); }
        };
    }

    private void HaneArama_Changed(object sender, TextChangedEventArgs e)
    {
        _aramaGecikme.Stop();
        _aramaGecikme.Start();
    }

    private async Task HaneAra()
    {
        try { HaneListesi.ItemsSource = await _api.HanelerAsync(HaneArama.Text); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Hane_Secildi(object sender, SelectionChangedEventArgs e)
    {
        if (HaneListesi.SelectedItem is not Hane h) return;
        _hane = h;
        HaneAdres.Text = $"{h.BasvuranAdSoyad} · {h.Adres} {h.Yer} · {h.Telefon} · {h.KisiSayisi} kişi";
        OzetGuncelle();
        try
        {
            var m = await _api.MukerrerAsync(h.Id);
            MukerrerListe.ItemsSource = m;
            MukerrerKutu.Visibility = m.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Personel_Secildi(object sender, SelectionChangedEventArgs e) => OzetGuncelle();

    private void Artir_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is KalemSatiri k) k.Miktar = (k.Sayi + 1).ToString("0.##", Ui.Tr);
    }

    private void Azalt_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is KalemSatiri k) k.Miktar = Math.Max(0, k.Sayi - 1).ToString("0.##", Ui.Tr);
    }

    private void OzetGuncelle()
    {
        var p = PersonelListesi.SelectedItem as SahaPersoneli;
        var secilen = _kalemler.Where(k => k.Sayi > 0).ToList();
        OzetYazisi.Text =
            $"Hane: {(_hane is null ? "—" : _hane.DosyaNo)}\n" +
            $"Adres: {(_hane is null ? "—" : _hane.Yer)}\n" +
            $"Personel: {p?.AdSoyad ?? "—"}\n" +
            $"Kalemler: {(secilen.Count == 0 ? "—" : string.Join(", ", secilen.Select(k => $"{k.Urun.Ad} ×{k.Sayi:0.##}")))}";
    }

    private async void Gonder_Click(object sender, RoutedEventArgs e)
    {
        var p = PersonelListesi.SelectedItem as SahaPersoneli;
        var secilen = _kalemler.Where(k => k.Sayi > 0).ToList();
        var eksik = new List<string>();
        if (_hane is null) eksik.Add("ihtiyaç sahibi");
        if (secilen.Count == 0) eksik.Add("en az bir ürün");
        if (p is null) eksik.Add("saha personeli");
        if (eksik.Count > 0)
        {
            Ui.Bilgi("Lütfen seçin: " + string.Join(", ", eksik) + ".");
            return;
        }

        await Ui.Calistir(GonderButonu, async () =>
        {
            var c = await _api.GorevOlusturAsync(_hane!.Id, p!.Id, NotKutusu.Text.Trim() is { Length: > 0 } n ? n : null,
                secilen.Select(k => (k.Urun.Id, k.Sayi)));
            Ui.Bilgi($"{c.GorevNo} numaralı görev {p.AdSoyad} adlı personelin el terminaline gönderildi.\nDurumu panodan canlı izleyebilirsiniz.");
            DialogResult = true;
        });
    }
}
