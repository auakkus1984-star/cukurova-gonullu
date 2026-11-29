using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class DenetimSayfasi : UserControl, IYenilenebilir
{
    public record ModulSecenek(string Kod, string Ad);

    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private int _sayfa = 1, _toplam;
    private List<IslemKaydiBilgi> _liste = new();
    private bool _secenekler;

    public DenetimSayfasi()
    {
        InitializeComponent();
        Bas.SelectedDate = DateTime.Today.AddDays(-30);
        Bit.SelectedDate = DateTime.Today;
    }

    public async Task YenileAsync()
    {
        if (!_secenekler)
        {
            var s = await _api.DenetimSecenekleriAsync();
            Kisi.ItemsSource = new[] { new KisiSecenek { Id = Guid.Empty, AdSoyad = "Herkes" } }.Concat(s.Kullanicilar).ToList();
            Kisi.SelectedIndex = 0;
            Modul.ItemsSource = new[] { new ModulSecenek("", "Tüm modüller") }
                .Concat(s.Varliklar.Select(v => new ModulSecenek(v, DenetimEtiket.Modul(v))).OrderBy(m => m.Ad)).ToList();
            Modul.SelectedIndex = 0;
            _secenekler = true;
        }
        var kisi = Kisi.SelectedItem is KisiSecenek k && k.Id != Guid.Empty ? k.Id : (Guid?)null;
        var r = await _api.IslemKayitlariAsync(
            Bas.SelectedDate is DateTime b ? DateOnly.FromDateTime(b) : null,
            Bit.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null,
            kisi, (Modul.SelectedItem as ModulSecenek)?.Kod, Ara.Text, _sayfa);
        _liste = r.Kayitlar;
        _toplam = r.Toplam;
        Tablo.ItemsSource = _liste;
        var sayfaSayisi = Math.Max(1, (int)Math.Ceiling(_toplam / 500.0));
        Ozet.Text = $"{_toplam:#,##0} kayıt · sayfa {_sayfa} / {sayfaSayisi}";
        Onceki.IsEnabled = _sayfa > 1;
        Sonraki.IsEnabled = _sayfa < sayfaSayisi;
    }

    private async Task Yukle()
    {
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Listele_Click(object sender, RoutedEventArgs e) { _sayfa = 1; await Yukle(); }
    private async void Onceki_Click(object sender, RoutedEventArgs e) { _sayfa--; await Yukle(); }
    private async void Sonraki_Click(object sender, RoutedEventArgs e) { _sayfa++; await Yukle(); }
    private void Ara_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) Listele_Click(sender, e); }

    private void Yazdir_Click(object sender, RoutedEventArgs e)
    {
        if (_liste.Count == 0) { Ui.Bilgi("Yazdırılacak kayıt yok."); return; }
        var sutunlar = new List<TabloCiktisi.Sutun> { new("Tarih · saat", 115), new("Kişi", 1), new("İşlem", 1), new("Modül", 1), new("Ayrıntı", 2.4), new("IP", 95) };
        var satirlar = _liste.Select(x => new[] { x.TarihMetni, x.Kullanici, x.IslemMetni, x.ModulMetni, x.Detay ?? "", x.IpAdresi ?? "" }).ToList();
        var filtre = $"{Bas.SelectedDate:dd.MM.yyyy} – {Bit.SelectedDate:dd.MM.yyyy}";
        if (Kisi.SelectedItem is KisiSecenek k && k.Id != Guid.Empty) filtre += " · " + k.AdSoyad;
        if (Modul.SelectedItem is ModulSecenek m && m.Kod != "") filtre += " · " + m.Ad;
        TabloCiktisi.Yazdir("DENETİM İZİ (İŞLEM KAYITLARI)", filtre, new() { new("", sutunlar, satirlar) }, yatay: true,
            imzalar: new[] { "Denetim Kurulu", "Şube Başkanı" },
            not: _toplam > _liste.Count ? $"Not: Süzgece uyan {_toplam} kaydın {_liste.Count} tanesi (sayfa {_sayfa}) yazdırılmıştır." : null);
    }
}
