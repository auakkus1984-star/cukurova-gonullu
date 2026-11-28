using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Antetli, sayılı resmî yazı (A4). Başkan ıslak imzalar; "Microsoft Print to PDF" ile PDF de alınır.</summary>
public static class ResmiYaziCiktisi
{
    private const double A4Gen = 793.7, A4Yuk = 1122.5;

    public static void Yazdir(ResmiYazi y)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        var sayfa = Olustur(y);
        var boyut = new Size(A4Gen, A4Yuk);
        sayfa.Measure(boyut);
        sayfa.Arrange(new Rect(boyut));
        sayfa.UpdateLayout();
        pd.PrintVisual(sayfa, $"{y.SayiNo} {y.Konu}");
    }

    private static FrameworkElement Olustur(ResmiYazi y)
    {
        var gri = Ui.Renk("#5E5A56");
        var Y = HazirunCetveli.Yazi;

        var cerceve = new DockPanel { Width = A4Gen, Height = A4Yuk, Background = Brushes.White };

        // Alt bilgi (adres satırı)
        var dip = new StackPanel { Margin = new Thickness(70, 0, 70, 28) };
        dip.Children.Add(new Border { Height = 1, Background = Ui.Renk("#E6E2DD"), Margin = new Thickness(0, 0, 0, 6) });
        var dipYazi = Y("Türk Kızılay Adana Çukurova Şubesi · kizilaycukurovagonullu.com.tr", 9.5, null, gri, null);
        dipYazi.HorizontalAlignment = HorizontalAlignment.Center;
        dip.Children.Add(dipYazi);
        DockPanel.SetDock(dip, Dock.Bottom);
        cerceve.Children.Add(dip);

        var kok = new StackPanel();
        kok.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        var ic = new StackPanel { Margin = new Thickness(70, 34, 70, 0) };
        kok.Children.Add(ic);
        cerceve.Children.Add(kok);

        // Antet: ortada logo ve kurum adı
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 92, HorizontalAlignment = HorizontalAlignment.Center };
        ic.Children.Add(logo);
        var kurum = Y("TÜRK KIZILAY\nADANA ÇUKUROVA ŞUBESİ", 13, FontWeights.Bold, null, new Thickness(0, 8, 0, 24));
        kurum.TextAlignment = TextAlignment.Center;
        ic.Children.Add(kurum);

        // Sayı / tarih / konu
        var ust = new DockPanel();
        var tarih = Y(y.YaziTarihi.ToLocalTime().ToString("dd.MM.yyyy"), 12.5, null, null, null);
        DockPanel.SetDock(tarih, Dock.Right);
        ust.Children.Add(tarih);
        ust.Children.Add(Y($"Sayı : {y.SayiNo}", 12.5, null, null, null));
        ic.Children.Add(ust);
        ic.Children.Add(Y($"Konu : {y.Konu}", 12.5, null, null, new Thickness(0, 2, 0, 30)));

        // Muhatap
        var muhatap = Y(y.Muhatap, 13, FontWeights.Bold, null, new Thickness(0, 0, 0, 2));
        muhatap.TextAlignment = TextAlignment.Center;
        ic.Children.Add(muhatap);
        var il = Y("ADANA", 12.5, null, null, new Thickness(0, 0, 0, 26));
        il.TextAlignment = TextAlignment.Center;
        ic.Children.Add(il);

        // Metin: paragraflar, ilk satır girintili, iki yana yaslı
        foreach (var p in y.Metin.Replace("\r", "").Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var para = Y("        " + p.Replace("\n", " ").Trim(), 12.5, null, null, new Thickness(0, 0, 0, 12));
            para.TextAlignment = TextAlignment.Justify;
            para.LineHeight = 21;
            ic.Children.Add(para);
        }

        // İmza bloğu (sağda)
        var imza = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 34, 10, 0), MinWidth = 220 };
        imza.Children.Add(new Border { Height = 52 }); // ıslak imza alanı
        var ad = Y(y.ImzaAdSoyad, 12.5, FontWeights.Bold, null, null);
        ad.TextAlignment = TextAlignment.Center;
        imza.Children.Add(ad);
        var unvan = Y(y.ImzaUnvan, 12.5, null, null, null);
        unvan.TextAlignment = TextAlignment.Center;
        imza.Children.Add(unvan);
        ic.Children.Add(imza);

        // Ekler
        if (!string.IsNullOrWhiteSpace(y.Ekler))
        {
            ic.Children.Add(Y("EKLER:", 11.5, FontWeights.Bold, null, new Thickness(0, 24, 0, 2)));
            var n = 1;
            foreach (var ek in y.Ekler.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                ic.Children.Add(Y($"{n++}- {ek.Trim()}", 11.5, null, null, null));
        }
        return cerceve;
    }
}
