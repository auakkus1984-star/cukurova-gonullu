using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>A4 sayfanın üst yarısı bağışçıya, alt yarısı şube nüshası (koçan) olan bağış alındı belgesi.</summary>
public static class MakbuzCiktisi
{
    private const double A4Gen = 793.7, A4Yuk = 1122.5;

    public static void Yazdir(MakbuzBilgi m)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        var sayfa = new FixedPage { Width = A4Gen, Height = A4Yuk, Background = Brushes.White };
        var kok = new StackPanel { Width = A4Gen };
        kok.Children.Add(Nusha(m, "BAĞIŞÇI NÜSHASI"));
        kok.Children.Add(new Line
        {
            X1 = 30, X2 = A4Gen - 30, Stroke = Ui.Renk("#8A8682"), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 6, 4 },
            Margin = new Thickness(0, 6, 0, 6),
        });
        kok.Children.Add(Nusha(m, "ŞUBE NÜSHASI (KOÇAN)"));
        sayfa.Children.Add(kok);
        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(A4Gen, A4Yuk);
        var pc = new PageContent();
        ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
        doc.Pages.Add(pc);
        pd.PrintDocument(doc.DocumentPaginator, $"Bağış makbuzu {m.MakbuzNo}");
    }

    private static FrameworkElement Nusha(MakbuzBilgi m, string nusha)
    {
        var gri = Ui.Renk("#5E5A56");
        var kirmizi = Ui.Renk("#B3122B");
        var dis = new Border { Height = A4Yuk / 2 - 14, Padding = new Thickness(46, 26, 46, 16) };
        var s = new StackPanel();
        dis.Child = s;

        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var sag = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        sag.Children.Add(HazirunCetveli.Yazi($"No: {m.MakbuzNo}", 15, FontWeights.Bold, kirmizi));
        sag.Children.Add(HazirunCetveli.Yazi($"Tarih: {m.Tarih:dd.MM.yyyy}", 11.5, FontWeights.SemiBold));
        sag.Children.Add(HazirunCetveli.Yazi(nusha, 9.5, FontWeights.SemiBold, gri));
        DockPanel.SetDock(sag, Dock.Right);
        ust.Children.Add(sag);
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 64 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var ad = new StackPanel { Margin = new Thickness(14, 4, 0, 0) };
        ad.Children.Add(HazirunCetveli.Yazi("TÜRK KIZILAY", 10.5, FontWeights.SemiBold, gri));
        ad.Children.Add(HazirunCetveli.Yazi("Adana Çukurova Şubesi", 16, FontWeights.Bold));
        ad.Children.Add(HazirunCetveli.Yazi("kizilaycukurovagonullu.com.tr", 10, FontWeights.SemiBold, kirmizi));
        ust.Children.Add(ad);
        s.Children.Add(ust);

        var baslik = HazirunCetveli.Yazi("BAĞIŞ ALINDI BELGESİ", 18, FontWeights.Bold);
        baslik.HorizontalAlignment = HorizontalAlignment.Center;
        baslik.Margin = new Thickness(0, 2, 0, 12);
        s.Children.Add(baslik);
        if (m.Iptal)
        {
            var iptal = HazirunCetveli.Yazi($"İPTAL EDİLMİŞTİR — {m.IptalNedeni}", 13, FontWeights.Bold, kirmizi);
            iptal.HorizontalAlignment = HorizontalAlignment.Center;
            s.Children.Add(iptal);
        }

        s.Children.Add(Satir("Bağışçı", m.BagisciAdi));
        if (!string.IsNullOrWhiteSpace(m.KimlikNo)) s.Children.Add(Satir("T.C. kimlik / vergi no", m.KimlikNo!));
        if (!string.IsNullOrWhiteSpace(m.Adres)) s.Children.Add(Satir("Adres", m.Adres!));
        if (!string.IsNullOrWhiteSpace(m.Telefon)) s.Children.Add(Satir("Telefon", m.Telefon!));
        s.Children.Add(Satir("Bağışın amacı", string.IsNullOrWhiteSpace(m.Aciklama) ? "Genel bağış" : m.Aciklama!));
        s.Children.Add(Satir("Ödeme şekli", m.OdemeMetni));

        var tutar = new Border
        {
            BorderBrush = kirmizi, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(0, 10, 0, 0),
        };
        var tp = new StackPanel();
        tp.Children.Add(HazirunCetveli.Yazi(Para.Yaz(m.Tutar), 22, FontWeights.Bold, kirmizi));
        tp.Children.Add(HazirunCetveli.Yazi("Yalnız: " + Para.YaziIle(m.Tutar), 11.5, FontWeights.SemiBold));
        tutar.Child = tp;
        s.Children.Add(tutar);

        var alt = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        alt.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        alt.ColumnDefinitions.Add(new ColumnDefinition());
        var not = HazirunCetveli.Yazi("Yukarıda yazılı bağış Türk Kızılay Adana Çukurova Şubesi adına teslim alınmıştır. " +
                                      "Bağışınız için teşekkür ederiz. İyi ki varsınız.", 10, color: gri);
        not.TextWrapping = TextWrapping.Wrap;
        alt.Children.Add(not);
        var imza = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        imza.Children.Add(HazirunCetveli.Yazi("Teslim alan", 11, FontWeights.SemiBold));
        imza.Children.Add(HazirunCetveli.Yazi("Ad soyad · imza · mühür", 9.5, color: gri, margin: new Thickness(0, 30, 0, 0)));
        Grid.SetColumn(imza, 1);
        alt.Children.Add(imza);
        s.Children.Add(alt);
        return dis;
    }

    private static FrameworkElement Satir(string etiket, string deger)
    {
        var d = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
        var e = HazirunCetveli.Yazi(etiket, 11, FontWeights.SemiBold, Ui.Renk("#5E5A56"));
        e.Width = 170;
        DockPanel.SetDock(e, Dock.Left);
        d.Children.Add(e);
        var v = HazirunCetveli.Yazi(deger, 12);
        v.TextWrapping = TextWrapping.Wrap;
        d.Children.Add(v);
        return d;
    }
}
