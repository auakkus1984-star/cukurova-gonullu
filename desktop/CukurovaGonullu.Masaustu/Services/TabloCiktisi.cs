using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Logolu, sayfalı tablo çıktısı (kasa defteri, aidat listesi, muhasebe raporu vb.).</summary>
public static class TabloCiktisi
{
    public record Sutun(string Baslik, double Genislik, bool Sag = false); // Genislik < 10 ise oransal (*)
    public record Bolum(string Baslik, List<Sutun> Sutunlar, List<string[]> Satirlar, string[]? Toplam = null);

    public static void Yazdir(string baslik, string altBaslik, List<Bolum> bolumler, bool yatay, string[]? imzalar = null, string? not = null)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        if (yatay) pd.PrintTicket.PageOrientation = System.Printing.PageOrientation.Landscape;
        double en = yatay ? 1122.5 : 793.7, boy = yatay ? 793.7 : 1122.5;
        var kullanilabilir = boy - 150; // antet + dip

        // Satırları sayfalara yerleştir: her öğe (bölüm başlığı, tablo başlığı, satır) yaklaşık yükseklikle sayılır
        var sayfalar = new List<List<FrameworkElement>>();
        var mevcut = new List<FrameworkElement>();
        double dolu = 0;
        void Ekle(FrameworkElement e, double h)
        {
            if (dolu + h > kullanilabilir && mevcut.Count > 0) { sayfalar.Add(mevcut); mevcut = new(); dolu = 0; }
            mevcut.Add(e); dolu += h;
        }
        var ilk = true;
        foreach (var b in bolumler)
        {
            if (!string.IsNullOrEmpty(b.Baslik))
                Ekle(HazirunCetveli.Yazi(b.Baslik, 13, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, ilk ? 0 : 14, 0, 6)), ilk ? 26 : 40);
            ilk = false;
            Ekle(Satir(b.Sutunlar, b.Sutunlar.Select(s => s.Baslik).ToArray(), true, false), 26);
            foreach (var r in b.Satirlar) Ekle(Satir(b.Sutunlar, r, false, false), 26);
            if (b.Toplam is not null) Ekle(Satir(b.Sutunlar, b.Toplam, false, true), 28);
        }
        if (not is not null)
        {
            var n = HazirunCetveli.Yazi(not, 10, color: Ui.Renk("#5E5A56"), margin: new Thickness(0, 12, 0, 0));
            n.TextWrapping = TextWrapping.Wrap;
            Ekle(n, 50);
        }
        if (imzalar is { Length: > 0 })
        {
            var g = new Grid { Margin = new Thickness(0, 26, 0, 0) };
            for (var i = 0; i < imzalar.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition());
                var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                s.Children.Add(HazirunCetveli.Yazi(imzalar[i], 11, FontWeights.SemiBold));
                s.Children.Add(HazirunCetveli.Yazi("İmza", 9.5, color: Ui.Renk("#5E5A56"), margin: new Thickness(0, 30, 0, 0)));
                Grid.SetColumn(s, i);
                g.Children.Add(s);
            }
            Ekle(g, 90);
        }
        if (mevcut.Count > 0) sayfalar.Add(mevcut);

        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(en, boy);
        for (var p = 0; p < sayfalar.Count; p++)
        {
            var sayfa = new FixedPage { Width = en, Height = boy, Background = Brushes.White };
            sayfa.Children.Add(Sayfa(en, boy, baslik, altBaslik, sayfalar[p], p + 1, sayfalar.Count, p == 0));
            var pc = new PageContent();
            ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
            doc.Pages.Add(pc);
        }
        pd.PrintDocument(doc.DocumentPaginator, baslik);
    }

    private static FrameworkElement Satir(List<Sutun> sutunlar, string[] degerler, bool baslik, bool toplam)
    {
        var g = new Grid();
        for (var i = 0; i < sutunlar.Count; i++)
        {
            var w = sutunlar[i].Genislik;
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 10 ? new GridLength(w, GridUnitType.Star) : new GridLength(w) });
            var b = new Border
            {
                BorderBrush = Ui.Renk("#8A8682"), BorderThickness = new Thickness(i == 0 ? 1 : 0, baslik ? 1 : 0, 1, 1),
                Background = baslik ? Ui.Renk("#F3E3E5") : toplam ? Ui.Renk("#F6F5F3") : Brushes.White,
                Height = baslik ? 26 : 26, Padding = new Thickness(6, 0, 6, 0),
                Child = new TextBlock
                {
                    Text = i < degerler.Length ? degerler[i] : "", FontSize = baslik ? 10 : 10.5,
                    FontWeight = baslik || toplam ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis, FontFamily = new FontFamily("Segoe UI"),
                    HorizontalAlignment = sutunlar[i].Sag && !baslik ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                },
            };
            Grid.SetColumn(b, i);
            g.Children.Add(b);
        }
        return g;
    }

    private static FrameworkElement Sayfa(double en, double boy, string baslik, string altBaslik, List<FrameworkElement> icerik, int no, int toplam, bool ilk)
    {
        var gri = Ui.Renk("#5E5A56");
        var kok = new DockPanel { Width = en, Height = boy };
        var dip = new DockPanel { Margin = new Thickness(40, 0, 40, 18) };
        var sn = HazirunCetveli.Yazi($"Sayfa {no} / {toplam}", 9.5, color: gri);
        DockPanel.SetDock(sn, Dock.Right);
        dip.Children.Add(sn);
        dip.Children.Add(HazirunCetveli.Yazi($"{baslik} · {altBaslik} · Yazdırma: {DateTime.Now:dd.MM.yyyy HH:mm} · Çukurova Gönüllü", 9.5, color: gri));
        DockPanel.SetDock(dip, Dock.Bottom);
        kok.Children.Add(dip);

        var ic = new StackPanel();
        ic.Children.Add(new Border { Height = 7, Background = Ui.Renk("#D91E20") });
        var govde = new StackPanel { Margin = new Thickness(40, 16, 40, 10) };
        ic.Children.Add(govde);
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = ilk ? 54 : 40 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var sag = new StackPanel { Margin = new Thickness(14, 2, 0, 0) };
        sag.Children.Add(HazirunCetveli.Yazi("TÜRK KIZILAY · Adana Çukurova Şubesi", 10.5, FontWeights.SemiBold, gri));
        sag.Children.Add(HazirunCetveli.Yazi(baslik, ilk ? 17 : 14, FontWeights.Bold));
        sag.Children.Add(HazirunCetveli.Yazi(altBaslik, 11, FontWeights.SemiBold, Ui.Renk("#B3122B")));
        ust.Children.Add(sag);
        govde.Children.Add(ust);
        foreach (var e in icerik) govde.Children.Add(e);
        kok.Children.Add(ic);
        return kok;
    }
}
