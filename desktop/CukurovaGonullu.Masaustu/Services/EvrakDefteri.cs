using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Denetim için yatay A4 evrak kayıt defteri çıktısı.</summary>
public static class EvrakDefteri
{
    private const double En = 1122.5, Boy = 793.7;
    private const int SayfaSatir = 18;

    public static void Yazdir(List<EvrakOzet> liste, string baslik, string donem)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        pd.PrintTicket.PageOrientation = System.Printing.PageOrientation.Landscape;

        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(En, Boy);
        var parcalar = liste.Chunk(SayfaSatir).ToList();
        for (var p = 0; p < parcalar.Count; p++)
        {
            var sayfa = new FixedPage { Width = En, Height = Boy, Background = Brushes.White };
            sayfa.Children.Add(Sayfa(parcalar[p], baslik, donem, p + 1, parcalar.Count, liste.Count));
            var pc = new PageContent();
            ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
            doc.Pages.Add(pc);
        }
        pd.PrintDocument(doc.DocumentPaginator, $"{baslik} {donem}");
    }

    private static FrameworkElement Sayfa(EvrakOzet[] satirlar, string baslik, string donem, int no, int toplam, int adet)
    {
        var gri = Ui.Renk("#5E5A56");
        var kok = new DockPanel { Width = En, Height = Boy };

        var dip = new DockPanel { Margin = new Thickness(40, 0, 40, 18) };
        var sayfaNo = HazirunCetveli.Yazi($"Sayfa {no} / {toplam}", 9.5, color: gri);
        DockPanel.SetDock(sayfaNo, Dock.Right);
        dip.Children.Add(sayfaNo);
        dip.Children.Add(HazirunCetveli.Yazi($"{baslik} · {donem} · {adet} kayıt · Yazdırma: {DateTime.Now:dd.MM.yyyy HH:mm} · Çukurova Gönüllü", 9.5, color: gri));
        DockPanel.SetDock(dip, Dock.Bottom);
        kok.Children.Add(dip);

        var ic = new StackPanel();
        ic.Children.Add(new Border { Height = 7, Background = Ui.Renk("#D91E20") });
        var govde = new StackPanel { Margin = new Thickness(40, 18, 40, 10) };
        ic.Children.Add(govde);

        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 52 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var sag = new StackPanel { Margin = new Thickness(14, 2, 0, 0) };
        sag.Children.Add(HazirunCetveli.Yazi("TÜRK KIZILAY · Adana Çukurova Şubesi", 11, FontWeights.SemiBold, gri));
        sag.Children.Add(HazirunCetveli.Yazi(baslik, 17, FontWeights.Bold));
        sag.Children.Add(HazirunCetveli.Yazi(donem, 11.5, FontWeights.SemiBold, Ui.Renk("#B3122B")));
        ust.Children.Add(sag);
        govde.Children.Add(ust);

        var tablo = new Grid();
        double[] genislik = { 92, 66, 60, 1.25, 1.7, 112, 104, 74, 72 };
        foreach (var g in genislik)
            tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = g > 5 ? new GridLength(g) : new GridLength(g, GridUnitType.Star) });
        void Hucre(int satir, int sutun, string metin, bool baslikMi)
        {
            var b = new Border
            {
                BorderBrush = Ui.Renk("#8A8682"), BorderThickness = new Thickness(sutun == 0 ? 1 : 0, satir == 0 ? 1 : 0, 1, 1),
                Background = baslikMi ? Ui.Renk("#F3E3E5") : Brushes.White, MinHeight = baslikMi ? 26 : 29, Padding = new Thickness(5, 2, 5, 2),
                Child = new TextBlock
                {
                    Text = metin, FontSize = baslikMi ? 10 : 10.5, FontWeight = baslikMi ? FontWeights.Bold : FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxHeight = 30,
                    TextTrimming = TextTrimming.CharacterEllipsis, FontFamily = new FontFamily("Segoe UI"),
                },
            };
            Grid.SetRow(b, satir);
            Grid.SetColumn(b, sutun);
            tablo.Children.Add(b);
        }
        tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        string[] basliklar = { "Kayıt no", "Kayıt tarihi", "Yön", "Kurum", "Konu", "Evrak tarih · sayı", "Havale", "Son cevap", "Durum" };
        for (var i = 0; i < basliklar.Length; i++) Hucre(0, i, basliklar[i], true);
        for (var r = 0; r < satirlar.Length; r++)
        {
            var x = satirlar[r];
            tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var hucreler = new[]
            {
                x.KayitNo, x.TarihMetni, x.Yon == "Gelen" ? "Gelen" : "Giden", x.Kurum, x.Konu, x.BelgeMetni,
                x.HavaleEdilen ?? "", x.CevapGerekli ? x.SonCevapTarihi?.ToString("dd.MM.yyyy") ?? "" : "—", x.DurumMetni,
            };
            for (var i = 0; i < hucreler.Length; i++) Hucre(r + 1, i, hucreler[i], false);
        }
        govde.Children.Add(tablo);

        if (no == toplam)
        {
            var imza = new Grid { Margin = new Thickness(0, 22, 0, 0) };
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            imza.ColumnDefinitions.Add(new ColumnDefinition());
            string[] kisiler = { "Kayıt eden", "Şube Sekreteri", "Şube Başkanı" };
            for (var i = 0; i < 3; i++)
            {
                var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                s.Children.Add(HazirunCetveli.Yazi(kisiler[i], 11, FontWeights.SemiBold));
                s.Children.Add(HazirunCetveli.Yazi("İmza", 9.5, color: gri, margin: new Thickness(0, 26, 0, 0)));
                Grid.SetColumn(s, i);
                imza.Children.Add(s);
            }
            govde.Children.Add(imza);
        }

        kok.Children.Add(ic);
        return kok;
    }
}
