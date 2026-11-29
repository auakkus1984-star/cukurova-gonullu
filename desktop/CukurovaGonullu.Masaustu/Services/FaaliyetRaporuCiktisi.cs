using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Pages;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Genel kurul için A4 faaliyet raporu: 1) özet kutuları, 2) grafikler, 3) tablolar ve imzalar.</summary>
public static class FaaliyetRaporuCiktisi
{
    private const double En = 793.7, Boy = 1122.5;

    public static void Yazdir(FaaliyetRaporu r)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        var donem = $"{r.Baslangic:dd.MM.yyyy} – {r.Bitis:dd.MM.yyyy}";
        var baslik = r.Baslangic.Month == 1 && r.Baslangic.Day == 1 && r.Bitis.Year == r.Baslangic.Year
            ? $"{r.Baslangic.Year} YILI FAALİYET RAPORU" : "FAALİYET RAPORU";

        var sayfalar = new List<FrameworkElement>
        {
            Sayfa(baslik, donem, 1, OzetSayfasi(r)),
            Sayfa(baslik, donem, 2, GrafikSayfasi(r)),
            Sayfa(baslik, donem, 3, TabloSayfasi(r)),
        };
        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(En, Boy);
        foreach (var s in sayfalar)
        {
            var fp = new FixedPage { Width = En, Height = Boy, Background = Brushes.White };
            fp.Children.Add(s);
            var pc = new PageContent();
            ((System.Windows.Markup.IAddChild)pc).AddChild(fp);
            doc.Pages.Add(pc);
        }
        pd.PrintDocument(doc.DocumentPaginator, baslik);
    }

    private static FrameworkElement Sayfa(string baslik, string donem, int no, FrameworkElement icerik)
    {
        var gri = Ui.Renk("#5E5A56");
        var kok = new DockPanel { Width = En, Height = Boy };
        var dip = new DockPanel { Margin = new Thickness(40, 0, 40, 18) };
        var sn = HazirunCetveli.Yazi($"Sayfa {no} / 3", 9.5, color: gri);
        DockPanel.SetDock(sn, Dock.Right);
        dip.Children.Add(sn);
        dip.Children.Add(HazirunCetveli.Yazi($"{baslik} · {donem} · Hazırlanma: {DateTime.Now:dd.MM.yyyy} · Çukurova Gönüllü", 9.5, color: gri));
        DockPanel.SetDock(dip, Dock.Bottom);
        kok.Children.Add(dip);

        var ic = new StackPanel();
        ic.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        var govde = new StackPanel { Margin = new Thickness(40, 18, 40, 10) };
        ic.Children.Add(govde);
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = no == 1 ? 70 : 46 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var sag = new StackPanel { Margin = new Thickness(14, 4, 0, 0) };
        sag.Children.Add(HazirunCetveli.Yazi("TÜRK KIZILAY · Adana Çukurova Şubesi", 11, FontWeights.SemiBold, gri));
        sag.Children.Add(HazirunCetveli.Yazi(baslik, no == 1 ? 22 : 16, FontWeights.Bold));
        sag.Children.Add(HazirunCetveli.Yazi(donem, 12, FontWeights.SemiBold, Ui.Renk("#B3122B")));
        ust.Children.Add(sag);
        govde.Children.Add(ust);
        govde.Children.Add(icerik);
        kok.Children.Add(ic);
        return kok;
    }

    private static FrameworkElement OzetSayfasi(FaaliyetRaporu r)
    {
        var s = new StackPanel();
        var giris = HazirunCetveli.Yazi(
            "Bu rapor, şubemizin gönüllü, saha yardımı, kan bağışı, depo, mali ve kurumsal faaliyetlerini " +
            "Çukurova Gönüllü sistemindeki kayıtlardan otomatik olarak derlemektedir. Emeği geçen tüm gönüllülerimize teşekkür ederiz.", 11.5,
            color: Ui.Renk("#3A3436"), margin: new Thickness(0, 0, 0, 10));
        giris.TextWrapping = TextWrapping.Wrap;
        s.Children.Add(giris);
        foreach (var (baslik, kutular) in FaaliyetRaporuSayfasi.Bolumler(r))
        {
            s.Children.Add(HazirunCetveli.Yazi(baslik, 13.5, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, 12, 0, 6)));
            var g = new UniformGrid { Columns = 4 };
            foreach (var (deger, etiket) in kutular)
            {
                var k = new StackPanel();
                var d = HazirunCetveli.Yazi(deger, deger.Length > 12 ? 13 : 19, FontWeights.Bold);
                d.TextWrapping = TextWrapping.Wrap;
                k.Children.Add(d);
                var e = HazirunCetveli.Yazi(etiket, 9.5, color: Ui.Renk("#5E5A56"));
                e.TextWrapping = TextWrapping.Wrap;
                k.Children.Add(e);
                g.Children.Add(new Border
                {
                    BorderBrush = Ui.Renk("#E6E0DE"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 8, 8), Child = k, Background = Ui.Renk("#FBF9F8"),
                });
            }
            s.Children.Add(g);
        }
        return s;
    }

    private static FrameworkElement Grafik(string baslik, IReadOnlyList<string> etiketler, List<GrafikSerisi> seriler, Func<double, string> bicim)
    {
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, 22) };
        s.Children.Add(HazirunCetveli.Yazi(baslik, 13.5, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, 0, 0, 8)));
        var g = new CubukGrafik { Width = En - 80, Height = 300 };
        g.Ayarla(etiketler, seriler, bicim);
        g.Ciz(En - 80, 300);
        s.Children.Add(g);
        return s;
    }

    private static FrameworkElement GrafikSayfasi(FaaliyetRaporu r)
    {
        var s = new StackPanel();
        var et = r.Aylar.Select(a => a.Etiket).ToList();
        s.Children.Add(Grafik("Aylara göre yardım teslimatı", et,
            new() { new("Teslimat", CubukGrafik.Gelir, r.Aylar.Select(a => (double)a.Teslimat).ToList()) }, d => d.ToString("0")));
        s.Children.Add(Grafik("Aylara göre gelir ve gider", et, new()
        {
            new("Gelir", CubukGrafik.Gelir, r.Aylar.Select(a => (double)a.Gelir).ToList()),
            new("Gider", CubukGrafik.Gider, r.Aylar.Select(a => (double)a.Gider).ToList()),
        }, CubukGrafik.KisaPara));
        var fark = r.Mali.Gelir - r.Mali.Gider;
        var not = HazirunCetveli.Yazi($"Dönem toplamı: gelir {Para.Yaz(r.Mali.Gelir)}, gider {Para.Yaz(r.Mali.Gider)}, fark {Para.Yaz(fark)}.", 11.5, FontWeights.SemiBold);
        s.Children.Add(not);
        return s;
    }

    private static FrameworkElement Tablo(string baslik, string[] sutunlar, double[] genislik, IEnumerable<string[]> satirlar)
    {
        var s = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        s.Children.Add(HazirunCetveli.Yazi(baslik, 13.5, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, 0, 0, 6)));
        var g = new Grid();
        foreach (var w in genislik) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 10 ? new GridLength(w, GridUnitType.Star) : new GridLength(w) });
        var tum = new List<string[]> { sutunlar };
        tum.AddRange(satirlar);
        if (tum.Count == 1) tum.Add(sutunlar.Select((_, i) => i == 0 ? "Bu dönemde kayıt yok" : "").ToArray());
        for (var r = 0; r < tum.Count; r++)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var c = 0; c < sutunlar.Length; c++)
            {
                var b = new Border
                {
                    BorderBrush = Ui.Renk("#8A8682"), BorderThickness = new Thickness(c == 0 ? 1 : 0, r == 0 ? 1 : 0, 1, 1),
                    Background = r == 0 ? Ui.Renk("#F3E3E5") : Brushes.White, Padding = new Thickness(6, 4, 6, 4),
                    Child = HazirunCetveli.Yazi(tum[r][c], r == 0 ? 10 : 10.5, r == 0 ? FontWeights.Bold : FontWeights.Normal),
                };
                Grid.SetRow(b, r); Grid.SetColumn(b, c);
                g.Children.Add(b);
            }
        }
        s.Children.Add(g);
        return s;
    }

    private static FrameworkElement TabloSayfasi(FaaliyetRaporu r)
    {
        var s = new StackPanel();
        var i = 0;
        s.Children.Add(Tablo("En çok hizmet veren gönüllülerimiz", new[] { "#", "Gönüllü", "Teslimat", "Çağrı", "Saat" }, new[] { 30, 1.0, 70, 60, 60 },
            r.Gonullu.EnEmektar.Select(e => new[] { (++i).ToString(), e.AdSoyad, e.TeslimatSayisi.ToString(), e.CagriKatilim.ToString(), e.Toplam.ToString("0.#", Etiket.Tr) })));
        s.Children.Add(Tablo("En çok dağıtılan yardımlar", new[] { "Ürün", "Miktar" }, new[] { 1.0, 160 },
            r.Saha.Dagitilan.Select(d => new[] { d.Ad, d.MiktarMetni })));
        s.Children.Add(Tablo("Toplantılar", new[] { "Toplantı türü", "Sayı" }, new[] { 1.0, 80 },
            r.Kurumsal.ToplantiTurleri.Select(t => new[] { Toplanti_.Ad(t.Tur), t.Adet.ToString() })));

        var imza = new Grid { Margin = new Thickness(0, 26, 0, 0) };
        string[] kisiler = { "Şube Sekreteri", "Şube Başkanı", "Denetim Kurulu" };
        for (var k = 0; k < kisiler.Length; k++)
        {
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            p.Children.Add(HazirunCetveli.Yazi(kisiler[k], 11, FontWeights.SemiBold));
            p.Children.Add(HazirunCetveli.Yazi("İmza", 9.5, color: Ui.Renk("#5E5A56"), margin: new Thickness(0, 30, 0, 0)));
            Grid.SetColumn(p, k);
            imza.Children.Add(p);
        }
        s.Children.Add(imza);
        return s;
    }
}
