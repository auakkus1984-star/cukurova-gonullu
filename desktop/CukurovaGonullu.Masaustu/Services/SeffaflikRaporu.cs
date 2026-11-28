using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Logolu A4 aylık şeffaflık raporu. "Microsoft Print to PDF" seçilirse PDF olur.</summary>
public static class SeffaflikRaporu
{
    private const double A4Gen = 793.7, A4Yuk = 1122.5;

    public static List<KeyValuePair<string, string>> Kartlar(AylikRapor r) => new()
    {
        new("Teslimat", r.TeslimatSayisi.ToString("N0", Ui.Tr)),
        new("Ulaşılan hane", r.HaneSayisi.ToString("N0", Ui.Tr)),
        new("Ulaşılan kişi", r.UlasilanKisi.ToString("N0", Ui.Tr)),
        new("Sahada emek (saat)", r.SahaSaati.ToString("N1", Ui.Tr)),
        new("Aktif gönüllü", r.AktifGonullu.ToString("N0", Ui.Tr)),
        new("Yeni gönüllü", r.YeniGonullu.ToString("N0", Ui.Tr)),
        new("Bağış girişi / bağışçı", $"{r.BagisGirisSayisi} / {r.BagisciSayisi}"),
        new("Kan + afet çağrısı / gelen", $"{r.KanCagrisi + r.AfetCagrisi} / {r.CagriyaGelen}"),
    };

    public static void Yazdir(AylikRapor r)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        var sayfa = Olustur(r);
        var boyut = new Size(A4Gen, A4Yuk);
        sayfa.Measure(boyut);
        sayfa.Arrange(new Rect(boyut));
        sayfa.UpdateLayout();
        pd.PrintVisual(sayfa, $"Şeffaflık raporu {r.Donem}");
    }

    private static FrameworkElement Olustur(AylikRapor r)
    {
        var kirmizi = Ui.Renk("#B3122B");
        var gri = Ui.Renk("#5E5A56");
        var kok = new StackPanel { Width = A4Gen, Background = Brushes.White };
        kok.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        var ic = new StackPanel { Margin = new Thickness(56, 40, 56, 30) };
        kok.Children.Add(ic);

        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 86 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var ustYazi = new StackPanel { Margin = new Thickness(18, 6, 0, 0) };
        ustYazi.Children.Add(Yazi("TÜRK KIZILAY", 12, FontWeights.SemiBold, gri));
        ustYazi.Children.Add(Yazi("Adana Çukurova Şubesi", 20, FontWeights.Bold));
        ustYazi.Children.Add(Yazi("kizilaycukurovagonullu.com.tr", 12, FontWeights.SemiBold, kirmizi));
        ust.Children.Add(ustYazi);
        ic.Children.Add(ust);

        ic.Children.Add(Yazi("AYLIK ŞEFFAFLIK RAPORU", 22, FontWeights.Bold));
        ic.Children.Add(Yazi(r.Donem, 16, FontWeights.SemiBold, kirmizi, new Thickness(0, 2, 0, 16)));

        // Kartlar
        var kartlar = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 10) };
        foreach (var k in Kartlar(r))
        {
            var s = new StackPanel();
            s.Children.Add(Yazi(k.Key, 10.5, color: gri));
            s.Children.Add(Yazi(k.Value, 22, FontWeights.Bold));
            kartlar.Children.Add(new Border
            {
                Background = Ui.Renk("#FBF4F4"), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 8, 8), Child = s
            });
        }
        ic.Children.Add(kartlar);

        ic.Children.Add(Yazi(
            $"{r.Donem} döneminde {r.GorevAlanPersonel} saha personelimiz {r.HaneSayisi} haneye {r.TeslimatSayisi} teslimat yaptı; " +
            $"tüm teslimatlar imza, fotoğraf ve GPS konumuyla kayıt altına alındı. Görevler ortalama {r.OrtalamaTeslimSaat.ToString("N1", Ui.Tr)} saatte teslim edildi.",
            12.5, margin: new Thickness(0, 4, 0, 6)));

        // Ürünler ve mahalleler
        var tablo = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sol = new StackPanel();
        sol.Children.Add(Bolum("DAĞITILAN YARDIMLAR"));
        if (r.Urunler.Count == 0) sol.Children.Add(Yazi("Bu dönemde teslimat yok.", 12, color: gri));
        foreach (var u in r.Urunler.Take(14)) sol.Children.Add(Satir(u.Ad, u.MiktarMetni));
        tablo.Children.Add(sol);

        var sag = new StackPanel();
        Grid.SetColumn(sag, 2);
        sag.Children.Add(Bolum("MAHALLELERE GÖRE HANE"));
        foreach (var m in r.Mahalleler.Take(14)) sag.Children.Add(Satir(m.Mahalle, m.HaneSayisi.ToString()));
        tablo.Children.Add(sag);
        ic.Children.Add(tablo);

        ic.Children.Add(new Border { Height = 1, Background = Ui.Renk("#E6E2DD"), Margin = new Thickness(0, 26, 0, 10) });
        ic.Children.Add(Yazi("Bu rapor Çukurova Gönüllü sistemindeki kayıtlardan otomatik oluşturulmuştur. İhtiyaç sahiplerinin kişisel bilgileri raporda yer almaz.",
            10.5, color: gri));
        ic.Children.Add(Yazi($"Çukurova Gönüllü · Raks&Ay Yazılım tarafından şubeye armağandır · Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm}",
            10, color: gri, margin: new Thickness(0, 4, 0, 0)));

        return new Border { Width = A4Gen, Height = A4Yuk, Background = Brushes.White, Child = kok };
    }

    private static TextBlock Yazi(string metin, double boyut, FontWeight? kalinlik = null, Brush? color = null, Thickness? margin = null) => new()
    {
        Text = metin, FontSize = boyut, FontWeight = kalinlik ?? FontWeights.Normal, Foreground = color ?? Ui.Renk("#1C1B1A"),
        TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Segoe UI"), Margin = margin ?? new Thickness(0)
    };

    private static FrameworkElement Bolum(string baslik) => Yazi(baslik, 11, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, 6, 0, 6));

    private static FrameworkElement Satir(string sol, string sag)
    {
        var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        var s = Yazi(sag, 12.5, FontWeights.SemiBold);
        DockPanel.SetDock(s, Dock.Right);
        d.Children.Add(s);
        d.Children.Add(Yazi(sol, 12.5));
        return d;
    }
}
