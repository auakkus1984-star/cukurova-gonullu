using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>
/// Dernek "Üye Giriş Bildirgesi" düzeninde, Türk Kızılay logolu A4 üye formu.
/// Üye verilirse doldurulmuş, verilmezse elle doldurmak için boş basılır.
/// </summary>
public static class UyeFormuCiktisi
{
    private const double En = 793.7, Boy = 1122.5;

    public static void Yazdir(Uye? u, byte[]? foto)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;
        var sayfa = new FixedPage { Width = En, Height = Boy, Background = Brushes.White };
        sayfa.Children.Add(Sayfa(u, foto));
        var doc = new FixedDocument();
        doc.DocumentPaginator.PageSize = new Size(En, Boy);
        var pc = new PageContent();
        ((System.Windows.Markup.IAddChild)pc).AddChild(sayfa);
        doc.Pages.Add(pc);
        pd.PrintDocument(doc.DocumentPaginator, u is null ? "Boş üye formu" : $"Üye formu {u.AdSoyad}");
    }

    private static readonly Brush Kirmizi = Ui.Renk("#B3122B");
    private static readonly Brush Gri = Ui.Renk("#5E5A56");
    private static readonly Brush Cizgi = Ui.Renk("#8A8682");

    private static TextBlock Y(string m, double b, FontWeight? k = null, Brush? r = null) =>
        new() { Text = m, FontSize = b, FontWeight = k ?? FontWeights.Normal, Foreground = r ?? Brushes.Black, FontFamily = new FontFamily("Segoe UI"), TextWrapping = TextWrapping.Wrap };

    /// <summary>Etiket : değer (değer yoksa noktalı doldurma çizgisi)</summary>
    private static FrameworkElement Satir(string etiket, string? deger, double etiketGenislik = 150)
    {
        var d = new DockPanel { Margin = new Thickness(0, 2.5, 0, 2.5), LastChildFill = true };
        var e = Y(etiket, 10.5, FontWeights.SemiBold);
        e.Width = etiketGenislik;
        DockPanel.SetDock(e, Dock.Left);
        d.Children.Add(e);
        var iki = Y(":", 10.5);
        iki.Margin = new Thickness(0, 0, 6, 0);
        DockPanel.SetDock(iki, Dock.Left);
        d.Children.Add(iki);
        // Değer yazılı ya da boş; her durumda altı çizgili (elle doldurulabilsin)
        var alan = new Border { BorderBrush = Cizgi, BorderThickness = new Thickness(0, 0, 0, 0.8), MinHeight = 17 };
        if (!string.IsNullOrWhiteSpace(deger)) alan.Child = Y(deger!, 11);
        d.Children.Add(alan);
        return d;
    }

    private static FrameworkElement IkiSutun(FrameworkElement sol, FrameworkElement sag)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.Children.Add(sol);
        Grid.SetColumn(sag, 2);
        g.Children.Add(sag);
        return g;
    }

    private static TextBlock Bolum(string m)
    {
        var t = Y(m, 11.5, FontWeights.Bold, Kirmizi);
        t.Margin = new Thickness(0, 10, 0, 4);
        return t;
    }

    private static string T(DateOnly? d) => d?.ToString("dd.MM.yyyy") ?? "";

    private static FrameworkElement Sayfa(Uye? u, byte[]? foto)
    {
        var kok = new StackPanel { Width = En };
        kok.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        var s = new StackPanel { Margin = new Thickness(48, 16, 48, 0) };
        kok.Children.Add(s);

        // Antet + fotoğraf kutusu
        var ust = new DockPanel();
        var fotoKutu = new Border { Width = 105, Height = 135, BorderBrush = Cizgi, BorderThickness = new Thickness(1), Margin = new Thickness(12, 0, 0, 0) };
        if (foto is not null) fotoKutu.Child = new Image { Source = Ui.Resim(foto), Stretch = Stretch.UniformToFill };
        else fotoKutu.Child = new TextBlock { Text = "Fotoğraf", Foreground = Gri, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 11 };
        DockPanel.SetDock(fotoKutu, Dock.Right);
        ust.Children.Add(fotoKutu);
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 78, VerticalAlignment = VerticalAlignment.Top };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var antet = new StackPanel { Margin = new Thickness(16, 6, 0, 0) };
        antet.Children.Add(Y("TÜRK KIZILAY", 12, FontWeights.SemiBold, Gri));
        antet.Children.Add(Y("ADANA ÇUKUROVA ŞUBESİ", 17, FontWeights.Bold));
        antet.Children.Add(Y("ÜYE GİRİŞ BİLDİRGESİ", 21, FontWeights.Bold, Kirmizi));
        var no = Y(u?.UyeNo is { } n ? $"Üye no: {n}" : "Üye no: ..............", 10.5, FontWeights.SemiBold, Gri);
        no.Margin = new Thickness(0, 6, 0, 0);
        antet.Children.Add(no);
        ust.Children.Add(antet);
        s.Children.Add(ust);

        // Kimlik
        s.Children.Add(Bolum("1. Kimlik bilgileri"));
        s.Children.Add(Satir("Adı ve soyadı", u?.AdSoyad));
        s.Children.Add(IkiSutun(Satir("T.C. kimlik no", u?.TcKimlikNo, 110), Satir("Cinsiyet", u?.Cinsiyet, 90)));
        s.Children.Add(IkiSutun(Satir("Baba adı", u?.BabaAdi, 110), Satir("Ana adı", u?.AnaAdi, 90)));
        s.Children.Add(IkiSutun(Satir("Doğum yeri", u?.DogumYeri, 110), Satir("Doğum tarihi", T(u?.DogumTarihi), 90)));
        s.Children.Add(IkiSutun(Satir("Medeni hali", u?.MedeniHal, 110), Satir("Kan grubu", u?.KanGrubu, 90)));
        s.Children.Add(IkiSutun(Satir("Öğrenim durumu", u?.OgrenimDurumu, 110), Satir("Mesleği", u?.Meslek, 90)));

        // Nüfus
        s.Children.Add(Bolum("2. Nüfusa kayıtlı olduğu yer"));
        s.Children.Add(IkiSutun(Satir("İli", u?.NufusIl, 110), Satir("İlçesi", u?.NufusIlce, 90)));
        s.Children.Add(IkiSutun(Satir("Mahalle / köy", u?.NufusMahalleKoy, 110), Satir("Cilt no", u?.CiltNo, 90)));
        s.Children.Add(IkiSutun(Satir("Aile sıra no", u?.AileSiraNo, 110), Satir("Sıra no", u?.SiraNo, 90)));

        // İletişim
        s.Children.Add(Bolum("3. İletişim ve iş bilgileri"));
        s.Children.Add(IkiSutun(Satir("Cep telefonu", u?.Telefon, 110), Satir("E-posta", u?.Eposta, 90)));
        s.Children.Add(Satir("İşi / iş yeri", u?.IsYeri));
        s.Children.Add(Satir("İkametgâh adresi", u?.IkametAdresi));
        if (string.IsNullOrWhiteSpace(u?.IkametAdresi)) s.Children.Add(Satir("", null));
        s.Children.Add(Satir("İş adresi", u?.IsAdresi));

        // Beyan
        var beyanBaslik = Y("TÜRK KIZILAY ADANA ÇUKUROVA ŞUBE BAŞKANLIĞINA", 12, FontWeights.Bold);
        beyanBaslik.HorizontalAlignment = HorizontalAlignment.Center;
        beyanBaslik.Margin = new Thickness(0, 14, 0, 6);
        s.Children.Add(beyanBaslik);
        var beyan = Y("Türk Kızılay Tüzüğü'nü okudum; tüzükte belirtilen amaçların gerçekleştirilmesine katkıda bulunmak istiyorum. " +
                      "Dernekler mevzuatına göre derneğe üye olmama engel teşkil eden yasal bir durumum bulunmamaktadır. " +
                      "Yukarıdaki bilgilerin doğruluğunu taahhüt eder, üyeliğimin kabulünü arz ederim.", 11);
        beyan.TextAlignment = TextAlignment.Justify;
        s.Children.Add(beyan);
        var kvkk = Y((u?.KvkkOnay == true ? "☑" : "☐") + "  Kişisel verilerimin üyelik işlemlerinin yürütülmesi amacıyla 6698 sayılı KVKK kapsamında işlenmesine onay veriyorum.", 9.5, r: Gri);
        kvkk.Margin = new Thickness(0, 6, 0, 0);
        s.Children.Add(kvkk);

        var imza = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        imza.ColumnDefinitions.Add(new ColumnDefinition());
        imza.ColumnDefinitions.Add(new ColumnDefinition());
        imza.ColumnDefinitions.Add(new ColumnDefinition());
        string[] basliklar = { "Tavsiye eden üye", "Tavsiye eden üye", "Başvuru sahibi" };
        string?[] adlar = { u?.TavsiyeEden1, u?.TavsiyeEden2, u?.AdSoyad };
        for (var i = 0; i < 3; i++)
        {
            var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            p.Children.Add(Y(basliklar[i], 10.5, FontWeights.SemiBold));
            p.Children.Add(Y(string.IsNullOrWhiteSpace(adlar[i]) ? "Ad soyad: ...................." : adlar[i]!, 10.5));
            if (i == 2) p.Children.Add(Y($"Tarih: {(u?.BasvuruTarihi is { } b ? b.ToString("dd.MM.yyyy") : "..../..../20....")}", 10, r: Gri));
            var im = Y("İmza", 9.5, r: Gri);
            im.Margin = new Thickness(0, 22, 0, 0);
            p.Children.Add(im);
            Grid.SetColumn(p, i);
            imza.Children.Add(p);
        }
        s.Children.Add(imza);

        // Şube kullanımı
        var sube = new Border { BorderBrush = Kirmizi, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 12, 0, 0) };
        var sp = new StackPanel();
        sp.Children.Add(Y("ŞUBE KULLANIMI İÇİNDİR", 10, FontWeights.Bold, Kirmizi));
        sp.Children.Add(IkiSutun(Satir("YK karar tarihi", T(u?.KararTarihi), 105), Satir("Karar no", u?.KararNo, 70)));
        sp.Children.Add(IkiSutun(Satir("Üye no", u?.UyeNo, 105), Satir("Kaydeden", null, 70)));
        sube.Child = sp;
        s.Children.Add(sube);
        return kok;
    }
}
