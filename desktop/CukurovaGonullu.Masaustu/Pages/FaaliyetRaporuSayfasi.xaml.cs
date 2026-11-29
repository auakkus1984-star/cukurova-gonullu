using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class FaaliyetRaporuSayfasi : UserControl, IYenilenebilir
{
    private FaaliyetRaporu? _rapor;
    private bool _hazir;

    public FaaliyetRaporuSayfasi()
    {
        InitializeComponent();
        var y = DateTime.Today.Year;
        Donem.ItemsSource = new[] { $"{y} yılı", $"{y - 1} yılı", $"{y - 2} yılı", "Son 12 ay", "Özel aralık" };
        Donem.SelectedIndex = 0;
        _hazir = true;
        DonemUygula();
    }

    public Task YenileAsync() => Task.CompletedTask; // rapor elle hazırlanır

    private void Donem_Changed(object sender, SelectionChangedEventArgs e) { if (_hazir) DonemUygula(); }

    private void DonemUygula()
    {
        var y = DateTime.Today.Year;
        (DateTime, DateTime)? d = Donem.SelectedIndex switch
        {
            0 => (new DateTime(y, 1, 1), DateTime.Today),
            1 => (new DateTime(y - 1, 1, 1), new DateTime(y - 1, 12, 31)),
            2 => (new DateTime(y - 2, 1, 1), new DateTime(y - 2, 12, 31)),
            3 => (DateTime.Today.AddMonths(-12).AddDays(1), DateTime.Today),
            _ => null,
        };
        if (d is { } x) { Bas.SelectedDate = x.Item1; Bit.SelectedDate = x.Item2; }
        Bas.IsEnabled = Bit.IsEnabled = d is null;
    }

    private async void Hazirla_Click(object sender, RoutedEventArgs e)
    {
        if (Bas.SelectedDate is not DateTime b || Bit.SelectedDate is not DateTime t) { Ui.Bilgi("Tarih aralığını seçin."); return; }
        try
        {
            Bilgi.Text = "Hazırlanıyor…";
            _rapor = await ApiIstemci.Ornek.FaaliyetRaporuAsync(DateOnly.FromDateTime(b), DateOnly.FromDateTime(t));
            Goster(_rapor);
        }
        catch (Exception ex) { Bilgi.Text = ""; Ui.Hata(ex); }
    }

    public static List<(string Baslik, List<(string Deger, string Etiket)> Kutular)> Bolumler(FaaliyetRaporu r)
    {
        string S(decimal d) => d.ToString("#,##0.#", Etiket.Tr);
        return new()
        {
            ("🙋 Gönüllüler", new()
            {
                (r.Gonullu.AktifSaha.ToString(), "aktif saha gönüllüsü"), (r.Gonullu.Yeni.ToString(), "yeni katılan gönüllü"),
                ($"{r.Gonullu.BasvuruOnay}/{r.Gonullu.Basvuru}", "başvuru (onaylanan/gelen)"), (S(r.Gonullu.ToplamSaat), "toplam gönüllü saati"),
            }),
            ("📦 Saha yardımları", new()
            {
                (r.Saha.Teslimat.ToString(), "imzalı ve fotoğraflı teslimat"), (r.Saha.Hane.ToString(), "farklı haneye ulaşıldı"),
                (r.Saha.Kisi.ToString(), "kişiye dokunuldu (hane nüfusu)"),
            }),
            ("🩸 Kan bağışı ve afet", new()
            {
                (r.Cagri.Kan.ToString(), "kan bağışı çağrısı"), (r.Cagri.Afet.ToString(), "afet / toplanma çağrısı"),
                (r.Cagri.Geliyorum.ToString(), "olumlu yanıt"), (r.Cagri.Vardim.ToString(), "kez gönüllü yerinde"),
            }),
            ("🏬 Depo ve bağışçılar", new()
            {
                (r.Depo.Giris.ToString(), "stok girişi"), (r.Depo.AyniBagis.ToString(), "ayni bağış girişi"),
                (r.Depo.Cikis.ToString(), "stok çıkışı"), (r.Depo.YeniBagisci.ToString(), "yeni bağışçı"),
            }),
            ("💰 Mali özet", new()
            {
                (Para.Yaz(r.Mali.Gelir), "toplam gelir"), (Para.Yaz(r.Mali.Gider), "toplam gider"),
                ($"{r.Mali.MakbuzAdet} · {Para.Yaz(r.Mali.MakbuzToplam)}", "bağış makbuzu"), (Para.Yaz(r.Mali.Aidat), "üye aidatı"),
            }),
            ("🏛 Kurumsal", new()
            {
                (r.Kurumsal.Toplanti.ToString(), "toplantı"), (r.Kurumsal.ResmiYazi.ToString(), "resmî yazı"),
                (r.Kurumsal.GelenEvrak.ToString(), "gelen evrak"), (r.Kurumsal.GidenEvrak.ToString(), "giden evrak"),
            }),
        };
    }

    private void Goster(FaaliyetRaporu r)
    {
        Bilgi.Text = $"{r.Baslangic:dd.MM.yyyy} – {r.Bitis:dd.MM.yyyy} dönemi";
        Kutular.Children.Clear();
        foreach (var (baslik, kutular) in Bolumler(r))
        {
            Kutular.Children.Add(new TextBlock { Text = baslik, Style = (Style)FindResource("Baslik2"), FontSize = 16, Margin = new Thickness(0, 14, 0, 8) });
            var w = new WrapPanel();
            foreach (var (deger, etiket) in kutular)
            {
                var s = new StackPanel();
                s.Children.Add(new TextBlock { Text = deger, FontSize = 24, FontWeight = FontWeights.Bold });
                s.Children.Add(new TextBlock { Text = etiket, Style = (Style)FindResource("Aciklama") });
                w.Children.Add(new Border { Style = (Style)FindResource("KartKutu"), Child = s, Margin = new Thickness(0, 0, 12, 12), MinWidth = 190 });
            }
            Kutular.Children.Add(w);
        }
        var etiketler = r.Aylar.Select(a => a.Etiket).ToList();
        TeslimatGrafigi.Ayarla(etiketler, new() { new("Teslimat", CubukGrafik.Gelir, r.Aylar.Select(a => (double)a.Teslimat).ToList()) }, d => d.ToString("0"));
        MaliGrafik.Ayarla(etiketler, new()
        {
            new("Gelir", CubukGrafik.Gelir, r.Aylar.Select(a => (double)a.Gelir).ToList()),
            new("Gider", CubukGrafik.Gider, r.Aylar.Select(a => (double)a.Gider).ToList()),
        }, CubukGrafik.KisaPara);
        Emektar.ItemsSource = r.Gonullu.EnEmektar;
        Dagitilan.ItemsSource = r.Saha.Dagitilan;
        Grafikler.Visibility = Tablolar.Visibility = Visibility.Visible;
    }

    private void Yazdir_Click(object sender, RoutedEventArgs e)
    {
        if (_rapor is null) { Ui.Bilgi("Önce 'Hazırla' ile raporu oluşturun."); return; }
        FaaliyetRaporuCiktisi.Yazdir(_rapor);
    }
}
