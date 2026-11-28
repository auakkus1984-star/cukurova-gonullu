using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Logolu, imza sütunlu, çok sayfalı hazırun cetveli (ıslak imza için).</summary>
public static class HazirunCetveli
{
    private const double A4Gen = 793.7, A4Yuk = 1122.5;
    private const int IlkSayfaSatir = 16, DigerSayfaSatir = 24;

    public static void Yazdir(ToplantiDetay t)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;

        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(A4Gen, A4Yuk);

        // Boş satırlar: listede olmayıp gelenler için
        var satirlar = t.Katilimcilar.Select(k => (k.Sira.ToString(), k.AdSoyad, k.Unvan ?? "")).ToList();
        for (var i = 0; i < 4; i++) satirlar.Add(((satirlar.Count + 1).ToString(), "", ""));

        var parcalar = new List<List<(string, string, string)>> { satirlar.Take(IlkSayfaSatir).ToList() };
        for (var i = IlkSayfaSatir; i < satirlar.Count; i += DigerSayfaSatir) parcalar.Add(satirlar.Skip(i).Take(DigerSayfaSatir).ToList());

        for (var p = 0; p < parcalar.Count; p++)
        {
            var sayfa = new FixedPage { Width = A4Gen, Height = A4Yuk, Background = Brushes.White };
            var icerik = Sayfa(t, parcalar[p], p == 0, p == parcalar.Count - 1, p + 1, parcalar.Count);
            sayfa.Children.Add(icerik);
            var pc = new PageContent();
            ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
            doc.Pages.Add(pc);
        }
        pd.PrintDocument(doc.DocumentPaginator, $"Hazırun cetveli {t.SiraNo}");
    }

    private static FrameworkElement Sayfa(ToplantiDetay t, List<(string Sira, string Ad, string Unvan)> satirlar, bool ilk, bool son, int no, int toplam)
    {
        var gri = Ui.Renk("#5E5A56");
        var kok = new StackPanel { Width = A4Gen };
        kok.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        var ic = new StackPanel { Margin = new Thickness(50, 30, 50, 20) };
        kok.Children.Add(ic);

        // Antet
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = ilk ? 76 : 48 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var sag = new StackPanel { Margin = new Thickness(16, 4, 0, 0) };
        sag.Children.Add(Yazi("TÜRK KIZILAY", 11, FontWeights.SemiBold, gri));
        sag.Children.Add(Yazi("Adana Çukurova Şubesi", ilk ? 18 : 14, FontWeights.Bold));
        sag.Children.Add(Yazi("kizilaycukurovagonullu.com.tr", 11, FontWeights.SemiBold, Ui.Renk("#B3122B")));
        ust.Children.Add(sag);
        ic.Children.Add(ust);

        if (ilk)
        {
            var baslik = Yazi("HAZIRUN CETVELİ", 20, FontWeights.Bold);
            baslik.HorizontalAlignment = HorizontalAlignment.Center;
            ic.Children.Add(baslik);
            var alt = Yazi($"{t.Baslik.ToUpper(Ui.Tr)}", 13, FontWeights.SemiBold);
            alt.HorizontalAlignment = HorizontalAlignment.Center;
            alt.Margin = new Thickness(0, 2, 0, 10);
            ic.Children.Add(alt);
            ic.Children.Add(Bilgi("Sıra no", t.SiraNo));
            ic.Children.Add(Bilgi("Tarih / saat", t.Tarih.ToLocalTime().ToString("dd.MM.yyyy dddd HH:mm", Ui.Tr)));
            ic.Children.Add(Bilgi("Yer", t.Yer));
            if (t.Gundem.Count > 0)
            {
                ic.Children.Add(Yazi("GÜNDEM", 11, FontWeights.Bold, Ui.Renk("#B3122B"), new Thickness(0, 8, 0, 3)));
                foreach (var (g, i) in t.Gundem.Take(8).Select((x, n) => (x, n)))
                    ic.Children.Add(Yazi($"{i + 1}. {g}", 11.5, margin: new Thickness(0, 1, 0, 1)));
            }
            ic.Children.Add(new Border { Height = 12 });
        }

        // Tablo
        var tablo = new Grid();
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
        void Hucre(int satir, int sutun, string metin, bool baslik)
        {
            var b = new Border
            {
                BorderBrush = Ui.Renk("#8A8682"), BorderThickness = new Thickness(sutun == 0 ? 1 : 0, satir == 0 ? 1 : 0, 1, 1),
                Background = baslik ? Ui.Renk("#F3E3E5") : Brushes.White, Height = baslik ? 28 : 34, Padding = new Thickness(6, 0, 6, 0),
                Child = new TextBlock
                {
                    Text = metin, FontSize = baslik ? 11 : 12, FontWeight = baslik ? FontWeights.Bold : FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontFamily = new FontFamily("Segoe UI")
                }
            };
            Grid.SetRow(b, satir);
            Grid.SetColumn(b, sutun);
            tablo.Children.Add(b);
        }
        tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Hucre(0, 0, "No", true); Hucre(0, 1, "Adı Soyadı", true); Hucre(0, 2, "Görevi / Unvanı", true); Hucre(0, 3, "İmza", true);
        for (var r = 0; r < satirlar.Count; r++)
        {
            tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Hucre(r + 1, 0, satirlar[r].Sira, false); Hucre(r + 1, 1, satirlar[r].Ad, false);
            Hucre(r + 1, 2, satirlar[r].Unvan, false); Hucre(r + 1, 3, "", false);
        }
        ic.Children.Add(tablo);

        if (son)
        {
            var imza = new Grid { Margin = new Thickness(0, 30, 0, 0) };
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            var s1 = ImzaKutusu("Toplantı Başkanı");
            var s2 = ImzaKutusu("Yazman / Raportör");
            Grid.SetColumn(s2, 1);
            imza.Children.Add(s1);
            imza.Children.Add(s2);
            ic.Children.Add(imza);
        }

        var dip = new DockPanel { Margin = new Thickness(50, 0, 50, 0) };
        var sayfaNo = Yazi($"Sayfa {no} / {toplam}", 9.5, color: gri);
        DockPanel.SetDock(sayfaNo, Dock.Right);
        dip.Children.Add(sayfaNo);
        dip.Children.Add(Yazi($"{t.Baslik} · {t.SiraNo} · Çukurova Gönüllü", 9.5, color: gri));

        var cerceve = new DockPanel { Width = A4Gen, Height = A4Yuk };
        DockPanel.SetDock(dip, Dock.Bottom);
        dip.Margin = new Thickness(50, 0, 50, 22);
        cerceve.Children.Add(dip);
        cerceve.Children.Add(kok);
        return cerceve;
    }

    private static FrameworkElement ImzaKutusu(string baslik)
    {
        var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        s.Children.Add(Yazi(baslik, 12, FontWeights.SemiBold));
        s.Children.Add(new Border { Width = 200, Height = 1, Background = Ui.Renk("#8A8682"), Margin = new Thickness(0, 46, 0, 4) });
        s.Children.Add(Yazi("Ad Soyad / İmza", 10, color: Ui.Renk("#5E5A56")));
        return s;
    }

    private static FrameworkElement Bilgi(string etiket, string deger)
    {
        var d = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
        var e = Yazi(etiket, 12, color: Ui.Renk("#5E5A56"));
        e.Width = 100;
        DockPanel.SetDock(e, Dock.Left);
        d.Children.Add(e);
        d.Children.Add(Yazi(deger, 12, FontWeights.SemiBold));
        return d;
    }

    internal static TextBlock Yazi(string metin, double boyut, FontWeight? kalinlik = null, Brush? color = null, Thickness? margin = null) => new()
    {
        Text = metin, FontSize = boyut, FontWeight = kalinlik ?? FontWeights.Normal, Foreground = color ?? Ui.Renk("#1C1B1A"),
        TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Segoe UI"), Margin = margin ?? new Thickness(0)
    };
}
