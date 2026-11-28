using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class ToplantiSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private ToplantiCevabi? _secili;

    public ToplantiSayfasi() => InitializeComponent();

    public async Task YenileAsync()
    {
        var id = _secili?.Toplanti.Id;
        var liste = await _api.ToplantilarAsync();
        Tablo.ItemsSource = liste;
        BosYazisi.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (id is not null) Tablo.SelectedItem = liste.FirstOrDefault(t => t.Id == id);
    }

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not ToplantiOzet t) return;
        await DetayYukle(t.Id);
    }

    private async Task DetayYukle(Guid id)
    {
        try
        {
            var c = await _api.ToplantiAsync(id);
            _secili = c;
            var t = c.Toplanti;
            SecimYok.Visibility = Visibility.Collapsed;
            Detay.Visibility = Visibility.Visible;
            DBaslik.Text = t.Baslik;
            DBilgi.Text = $"Sıra no {t.SiraNo} · {Etiket.Tarih(t.Tarih)} · {t.Yer}";
            GundemListe.ItemsSource = t.Gundem.Select((g, i) => $"{i + 1}. {g}").ToList();
            KatilimciListe.ItemsSource = t.Katilimcilar;
            KatilimOzetGuncelle();
            foreach (var k in t.Katilimcilar) k.PropertyChanged += (_, _) => KatilimOzetGuncelle();
            TaramaAcButonu.Visibility = c.TaramaVar ? Visibility.Visible : Visibility.Collapsed;
            TaramaButonu.Content = c.TaramaVar ? "Taramayı değiştir" : "İmzalı taramayı ekle";
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void KatilimOzetGuncelle()
    {
        if (_secili is null) return;
        var l = _secili.Toplanti.Katilimcilar;
        KatilimOzet.Text = $"{l.Count(k => k.Katildi == true)} katıldı / {l.Count} kişi";
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new ToplantiPenceresi(null) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true) return;
        await Yenile();
        if (Tablo.ItemsSource is List<ToplantiOzet> l && l.FirstOrDefault(t => t.Id == d.KaydedilenId) is { } yeni) Tablo.SelectedItem = yeni;
    }

    private async void Duzenle_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        var d = new ToplantiPenceresi(_secili.Toplanti) { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true) return;
        await Yenile();
        await DetayYukle(_secili.Toplanti.Id);
    }

    private void Yazdir_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        try { HazirunCetveli.Yazdir(_secili.Toplanti); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Katilim_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        await Ui.Calistir(KatilimButonu, async () =>
        {
            await _api.KatilimKaydetAsync(_secili.Toplanti.Id, _secili.Toplanti.Katilimcilar);
            Ui.Bilgi("Katılım kaydedildi.");
            await YenileAsync();
        });
    }

    private async void Tarama_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null || Ui.TaramaSec() is not { } dosya) return;
        await Ui.Calistir(TaramaButonu, async () =>
        {
            await _api.TaramaYukleAsync($"api/toplantilar/{_secili.Toplanti.Id}/tarama", dosya);
            Ui.Bilgi("Islak imzalı hazırun taraması eklendi.");
            await YenileAsync();
            await DetayYukle(_secili.Toplanti.Id);
        });
    }

    private async void TaramaAc_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        await Ui.Calistir(TaramaAcButonu, async () =>
            Ui.DosyaAc(await _api.MedyaAsync($"api/toplantilar/{_secili.Toplanti.Id}/tarama"), "hazirun_" + _secili.Toplanti.SiraNo.Replace('/', '-')));
    }

    private async Task Yenile()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
