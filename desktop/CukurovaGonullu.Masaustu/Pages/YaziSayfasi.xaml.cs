using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class YaziSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private ResmiYazi? _secili;

    public YaziSayfasi()
    {
        InitializeComponent();
        Durum.ItemsSource = Yazi_.Durumlar.Select(d => new KeyValuePair<string, string>(d.Kod, d.Ad)).ToList();
        Muhatap.ItemsSource = Yazi_.Muhataplar;
    }

    public async Task YenileAsync()
    {
        var id = _secili?.Id;
        var liste = await _api.YazilarAsync();
        Tablo.ItemsSource = liste;
        BosYazisi.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (id is not null) Tablo.SelectedItem = liste.FirstOrDefault(y => y.Id == id);
        try
        {
            var gunler = await _api.OzelGunlerAsync();
            Yaklasanlar.ItemsSource = gunler.Where(g => g.KalanGun is not null && g.KalanGun <= 90).Take(5).ToList();
        }
        catch { /* özel gün şeridi gelmezse liste yine çalışır */ }
    }

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not ResmiYazi y) return;
        try { Goster(await _api.YaziAsync(y.Id)); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Goster(ResmiYazi y)
    {
        _secili = y;
        SecimYok.Visibility = Visibility.Collapsed;
        Detay.Visibility = Visibility.Visible;
        DSayi.Text = $"Sayı: {y.SayiNo} · {y.YaziTarihi.ToLocalTime():dd.MM.yyyy}";
        DOto.Text = y.OtomatikHazirlandi ? "⚑ " + (y.Notlar ?? "Özel gün için otomatik hazırlandı.") : "";
        DOto.Visibility = y.OtomatikHazirlandi ? Visibility.Visible : Visibility.Collapsed;
        Durum.SelectedValue = y.Durum;
        Muhatap.Text = y.Muhatap;
        Konu.Text = y.Konu;
        Metin.Text = y.Metin;
        Ekler.Text = y.Ekler ?? "";
        ImzaAd.Text = y.ImzaAdSoyad;
        ImzaUnvan.Text = y.ImzaUnvan;
        TaramaAcButonu.Visibility = y.TaramaVar ? Visibility.Visible : Visibility.Collapsed;
        TaramaButonu.Content = y.TaramaVar ? "Taramayı değiştir" : "İmzalı taramayı ekle";
    }

    private ResmiYazi? FormdanAl()
    {
        if (_secili is null) return null;
        _secili.Muhatap = Muhatap.Text.Trim();
        _secili.Konu = Konu.Text.Trim();
        _secili.Metin = Metin.Text.Trim();
        _secili.Ekler = string.IsNullOrWhiteSpace(Ekler.Text) ? null : Ekler.Text.Trim();
        _secili.ImzaAdSoyad = ImzaAd.Text.Trim();
        _secili.ImzaUnvan = ImzaUnvan.Text.Trim();
        _secili.Durum = Durum.SelectedValue as string ?? _secili.Durum;
        return _secili;
    }

    private async Task<bool> KaydetAsync()
    {
        if (FormdanAl() is not { } y) return false;
        if (y.Muhatap.Length == 0 || y.Konu.Length == 0 || y.Metin.Length == 0) { Ui.Bilgi("Muhatap, konu ve metin boş olamaz."); return false; }
        var kayitli = await _api.YaziGuncelleAsync(y);
        await YenileAsync();
        Goster(kayitli);
        return true;
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e) =>
        await Ui.Calistir(KaydetButonu, async () => { if (await KaydetAsync()) Ui.Bilgi("Kaydedildi."); });

    private async void Yazdir_Click(object sender, RoutedEventArgs e)
    {
        await Ui.Calistir(YazdirButonu, async () =>
        {
            if (!await KaydetAsync() || _secili is null) return;
            ResmiYaziCiktisi.Yazdir(_secili);
            if (_secili.Durum == "Taslak" && Ui.Onay("Yazı imzaya sunuldu olarak işaretlensin mi?"))
            {
                _secili.Durum = "ImzaBekliyor";
                Goster(await _api.YaziGuncelleAsync(_secili));
                await YenileAsync();
            }
        });
    }

    private async void Tarama_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null || Ui.TaramaSec() is not { } dosya) return;
        await Ui.Calistir(TaramaButonu, async () =>
        {
            await _api.TaramaYukleAsync($"api/yazilar/{_secili.Id}/tarama", dosya);
            Ui.Bilgi("Islak imzalı tarama eklendi; yazı \"Gönderildi\" olarak işaretlendi.");
            await YenileAsync();
            Goster(await _api.YaziAsync(_secili.Id));
        });
    }

    private async void TaramaAc_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        await Ui.Calistir(TaramaAcButonu, async () =>
            Ui.DosyaAc(await _api.MedyaAsync($"api/yazilar/{_secili.Id}/tarama"), _secili.SayiNo.Replace('/', '-')));
    }

    private async void Yeni_Click(object sender, RoutedEventArgs e)
    {
        var d = new YaziPenceresi { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true || d.Olusan is null) return;
        try
        {
            await YenileAsync();
            if (Tablo.ItemsSource is List<ResmiYazi> l && l.FirstOrDefault(x => x.Id == d.Olusan.Id) is { } yeni) Tablo.SelectedItem = yeni;
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void OzelGunler_Click(object sender, RoutedEventArgs e)
    {
        new OzelGunlerPenceresi { Owner = Window.GetWindow(this) }.ShowDialog();
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }
}
