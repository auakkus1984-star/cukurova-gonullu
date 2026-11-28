using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class ToplantiPenceresi : Window
{
    private readonly ToplantiDetay? _mevcut;
    private readonly ObservableCollection<Katilimci> _liste = new();
    public Guid KaydedilenId { get; private set; }

    public ToplantiPenceresi(ToplantiDetay? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni toplantı" : $"{mevcut.Baslik} · {mevcut.SiraNo}";
        Tur.ItemsSource = Toplanti_.Turler.Select(t => new KeyValuePair<string, string>(t.Kod, t.Ad)).ToList();
        Liste.ItemsSource = _liste;

        if (mevcut is not null)
        {
            Tur.SelectedValue = mevcut.Tur;
            Olaganustu.IsChecked = mevcut.Olaganustu;
            var yerel = mevcut.Tarih.ToLocalTime();
            Tarih.SelectedDate = yerel.Date;
            Saat.Text = yerel.ToString("HH:mm");
            SiraNo.Text = mevcut.SiraNo;
            Yer.Text = mevcut.Yer;
            Gundem.Text = string.Join(Environment.NewLine, mevcut.Gundem);
            foreach (var k in mevcut.Katilimcilar) _liste.Add(new Katilimci { AdSoyad = k.AdSoyad, Unvan = k.Unvan, UyeId = k.UyeId, KullaniciId = k.KullaniciId });
        }
        else
        {
            Tur.SelectedIndex = 0;
            Tarih.SelectedDate = DateTime.Today.AddDays(7);
            Gundem.Text = "Açılış ve yoklama\nGeçen toplantı kararlarının okunması\n[GÜNDEM MADDESİ]\nDilek ve temenniler\nKapanış";
        }
        SayiGuncelle();
        _liste.CollectionChanged += (_, _) => SayiGuncelle();
    }

    private void SayiGuncelle() => KatilimciBaslik.Text = $"Hazırun listesi ({_liste.Count} kişi)";

    private async void Doldur_Click(object sender, RoutedEventArgs e)
    {
        if (Tur.SelectedValue is not string tur) return;
        if (_liste.Count > 0 && !Ui.Onay("Mevcut liste silinip seçilen türe göre yeniden doldurulsun mu?")) return;
        try
        {
            var oneri = await ApiIstemci.Ornek.HazirunOnerisiAsync(tur);
            _liste.Clear();
            foreach (var k in oneri) _liste.Add(k);
            if (oneri.Count == 0)
                Ui.Bilgi(tur == "Gonullu" ? "Sistemde aktif gönüllü yok." : "Bu kurula kayıtlı üye yok. Üyeler ve Kurullar ekranından ekleyebilirsiniz.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Ekle_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(YeniAd.Text)) return;
        _liste.Add(new Katilimci { AdSoyad = YeniAd.Text.Trim(), Unvan = string.IsNullOrWhiteSpace(YeniUnvan.Text) ? null : YeniUnvan.Text.Trim() });
        YeniAd.Clear();
        YeniUnvan.Clear();
        YeniAd.Focus();
    }

    private void Cikar_Click(object sender, RoutedEventArgs e)
    {
        foreach (var k in Liste.SelectedItems.OfType<Katilimci>().ToList()) _liste.Remove(k);
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (Tur.SelectedValue is not string tur) { Ui.Bilgi("Toplantı türünü seçin."); return; }
        if (Tarih.SelectedDate is not DateTime gun) { Ui.Bilgi("Tarihi seçin."); return; }
        if (!TimeSpan.TryParseExact(Saat.Text.Trim(), new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out var saat))
        { Ui.Bilgi("Saati 18:00 biçiminde yazın."); return; }
        if (string.IsNullOrWhiteSpace(Yer.Text)) { Ui.Bilgi("Toplantı yerini yazın."); return; }

        var tarih = DateTime.SpecifyKind(gun.Date + saat, DateTimeKind.Local);
        var govde = new
        {
            tur, olaganustu = Olaganustu.IsChecked == true, siraNo = string.IsNullOrWhiteSpace(SiraNo.Text) ? null : SiraNo.Text.Trim(),
            tarih, yer = Yer.Text.Trim(),
            gundem = Gundem.Text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList(),
            notlar = (string?)null,
            katilimcilar = _liste.Select(k => new { k.AdSoyad, k.Unvan, k.UyeId, k.KullaniciId }).ToList(),
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            var c = await ApiIstemci.Ornek.ToplantiKaydetAsync(_mevcut?.Id, govde);
            KaydedilenId = c.GetProperty("id").GetGuid();
            DialogResult = true;
        });
    }
}
