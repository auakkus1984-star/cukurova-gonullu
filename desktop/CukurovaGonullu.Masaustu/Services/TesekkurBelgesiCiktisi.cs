using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Yatay A4 teşekkür belgesi: çift çerçeve, logo, ad, saat, başkan imzası, doğrulama kodu.</summary>
public static class TesekkurBelgesiCiktisi
{
    private const double En = 1122.5, Boy = 793.7;

    public static void Yazdir(TesekkurBelgesiBilgi b)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        pd.PrintTicket.PageOrientation = System.Printing.PageOrientation.Landscape;

        var kirmizi = Ui.Renk("#B3122B");
        var gri = Ui.Renk("#5E5A56");
        var sayfa = new FixedPage { Width = En, Height = Boy, Background = Brushes.White };

        var dis = new Border { Width = En - 60, Height = Boy - 60, BorderBrush = kirmizi, BorderThickness = new Thickness(6), CornerRadius = new CornerRadius(4) };
        FixedPage.SetLeft(dis, 30); FixedPage.SetTop(dis, 30);
        var ic = new Border { Margin = new Thickness(8), BorderBrush = Ui.Renk("#D9A5AE"), BorderThickness = new Thickness(1.5), Padding = new Thickness(60, 34, 60, 26) };
        dis.Child = ic;
        sayfa.Children.Add(dis);

        var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        ic.Child = s;
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 92, HorizontalAlignment = HorizontalAlignment.Center };
        s.Children.Add(logo);
        s.Children.Add(Orta(HazirunCetveli.Yazi("Adana Çukurova Şubesi", 15, FontWeights.SemiBold, gri, new Thickness(0, 6, 0, 0))));
        s.Children.Add(Orta(HazirunCetveli.Yazi("TEŞEKKÜR BELGESİ", 40, FontWeights.Bold, kirmizi, new Thickness(0, 22, 0, 10))));
        s.Children.Add(Orta(HazirunCetveli.Yazi("Sayın", 16, color: gri)));
        s.Children.Add(Orta(HazirunCetveli.Yazi(b.AdSoyad, 34, FontWeights.Bold, margin: new Thickness(0, 2, 0, 14))));

        var ayrinti = new List<string>();
        if (b.TeslimatSayisi > 0) ayrinti.Add($"{b.TeslimatSayisi} yardım teslimatı");
        if (b.CagriKatilim > 0) ayrinti.Add($"{b.CagriKatilim} kan bağışı / afet çağrısına katılım");
        var metin = $"{b.Yil} yılında Türk Kızılay Adana Çukurova Şubesi bünyesinde " +
                    (b.Saat > 0 ? $"{b.Saat.ToString("0.#", Etiket.Tr)} saat " : "") + "gönüllü hizmet vererek" +
                    (ayrinti.Count > 0 ? $" ({string.Join(", ", ayrinti)})" : "") +
                    " insanlığa umut, ihtiyaç sahiplerine destek oldunuz. Özverili katkılarınız için şubemiz adına içtenlikle teşekkür ederiz. İyi ki varsınız.";
        var p = HazirunCetveli.Yazi(metin, 16.5, margin: new Thickness(0, 0, 0, 0));
        p.TextWrapping = TextWrapping.Wrap; p.TextAlignment = TextAlignment.Center; p.MaxWidth = 820; p.LineHeight = 26;
        s.Children.Add(Orta(p));

        var alt = new Grid { Margin = new Thickness(0, 38, 0, 0), Width = 880 };
        alt.ColumnDefinitions.Add(new ColumnDefinition());
        alt.ColumnDefinitions.Add(new ColumnDefinition());
        var tarih = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        tarih.Children.Add(HazirunCetveli.Yazi($"Adana, {b.OlusturmaTarihi.ToLocalTime():dd.MM.yyyy}", 13, FontWeights.SemiBold));
        tarih.Children.Add(HazirunCetveli.Yazi($"Belge kodu: {b.Kod}", 11.5, FontWeights.SemiBold, kirmizi, new Thickness(0, 6, 0, 0)));
        tarih.Children.Add(HazirunCetveli.Yazi($"Doğrulama: {b.DogrulamaAdresi.Replace("https://", "")}", 10, color: gri));
        alt.Children.Add(tarih);
        var imza = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        imza.Children.Add(Orta(HazirunCetveli.Yazi(b.Baskan, 15, FontWeights.Bold, margin: new Thickness(0, 38, 0, 0))));
        imza.Children.Add(Orta(HazirunCetveli.Yazi("Şube Başkanı", 12.5, color: gri)));
        Grid.SetColumn(imza, 1);
        alt.Children.Add(imza);
        s.Children.Add(alt);

        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(En, Boy);
        var pc = new PageContent();
        ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
        doc.Pages.Add(pc);
        pd.PrintDocument(doc.DocumentPaginator, $"Teşekkür belgesi {b.AdSoyad}");
    }

    private static FrameworkElement Orta(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; return e; }
}
