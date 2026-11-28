using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Logolu, imzalı A4 teslim tutanağı. Yazıcı seçiminde "Microsoft Print to PDF" seçilirse PDF olarak kaydedilir.</summary>
public static class TeslimTutanagi
{
    private const double A4Gen = 793.7, A4Yuk = 1122.5;

    public static void Yazdir(GorevDetay g, BitmapSource? imza, IReadOnlyList<BitmapSource> fotolar)
    {
        var pd = new PrintDialog();
        if (pd.ShowDialog() != true) return;

        var sayfa = SayfaOlustur(g, imza, fotolar);
        var boyut = new Size(A4Gen, A4Yuk);
        sayfa.Measure(boyut);
        sayfa.Arrange(new Rect(boyut));
        sayfa.UpdateLayout();
        pd.PrintVisual(sayfa, $"Teslim tutanağı {g.GorevNo}");
    }

    private static FrameworkElement SayfaOlustur(GorevDetay g, BitmapSource? imza, IReadOnlyList<BitmapSource> fotolar)
    {
        var kirmizi = Ui.Renk("#B3122B");
        var gri = Ui.Renk("#5E5A56");
        var t = g.Teslim ?? new TeslimBilgi();

        var kok = new StackPanel { Width = A4Gen, Background = Brushes.White };
        var ic = new StackPanel { Margin = new Thickness(56, 44, 56, 30) };
        kok.Children.Add(new Border { Height = 8, Background = Ui.Renk("#D91E20") });
        kok.Children.Add(ic);

        // Başlık
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Height = 86 };
        DockPanel.SetDock(logo, Dock.Left);
        ust.Children.Add(logo);
        var ustYazi = new StackPanel { Margin = new Thickness(18, 6, 0, 0) };
        ustYazi.Children.Add(Yazi("TÜRK KIZILAY", 12, FontWeights.SemiBold, gri));
        ustYazi.Children.Add(Yazi("Adana Çukurova Şubesi", 20, FontWeights.Bold));
        ustYazi.Children.Add(Yazi("kizilaycukurovagonullu.com.tr", 12, FontWeights.SemiBold, kirmizi));
        ust.Children.Add(ustYazi);
        ic.Children.Add(ust);

        ic.Children.Add(Yazi("YARDIM TESLİM TUTANAĞI", 22, FontWeights.Bold, margin: new Thickness(0, 4, 0, 2)));
        ic.Children.Add(Yazi($"Görev no: {g.GorevNo}   ·   Teslim tarihi: {Etiket.Tarih(g.TamamlanmaTarihi)}", 12, color: gri, margin: new Thickness(0, 0, 0, 16)));

        // Bilgiler
        var h = g.Hane;
        ic.Children.Add(Bolum("Yardım alan hane"));
        ic.Children.Add(Satir("Dosya no", h.DosyaNo));
        ic.Children.Add(Satir("Başvuran", h.BasvuranAdSoyad));
        ic.Children.Add(Satir("Adres", $"{h.Adres} {h.Yer}"));
        ic.Children.Add(Satir("Teslim alan", t.TeslimAlanAdSoyad ?? ""));

        ic.Children.Add(Bolum("Teslim edilenler"));
        foreach (var k in g.Kalemler) ic.Children.Add(Yazi("•  " + k.Metin, 13, margin: new Thickness(0, 2, 0, 2)));

        ic.Children.Add(Bolum("Teslimat bilgisi"));
        ic.Children.Add(Satir("Saha personeli", g.Personel.AdSoyad));
        ic.Children.Add(Satir("Konum", $"{t.TeslimEnlem:0.00000}, {t.TeslimBoylam:0.00000}" + (t.TeslimKonumHassasiyetMetre is null ? "" : $" (±{t.TeslimKonumHassasiyetMetre:0} m)")));
        ic.Children.Add(Satir("KVKK onayı", t.TeslimKvkkOnay ? "Teslim alan tarafından verildi" : "—"));

        // İmza + fotoğraflar
        var alt = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        alt.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        alt.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var imzaKutu = new StackPanel();
        imzaKutu.Children.Add(Yazi("Teslim alanın imzası", 12, FontWeights.SemiBold, gri));
        imzaKutu.Children.Add(new Border
        {
            BorderBrush = Ui.Renk("#D9D5D0"), BorderThickness = new Thickness(1), Height = 120, Margin = new Thickness(0, 6, 16, 0),
            Child = imza is null ? null : new Image { Source = imza, Stretch = Stretch.Uniform, Margin = new Thickness(6) }
        });
        alt.Children.Add(imzaKutu);

        var fotoKutu = new StackPanel();
        Grid.SetColumn(fotoKutu, 1);
        fotoKutu.Children.Add(Yazi("Teslim fotoğrafları", 12, FontWeights.SemiBold, gri));
        var fotoSira = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        foreach (var f in fotolar.Take(3))
            fotoSira.Children.Add(new Border
            {
                Width = 126, Height = 120, Margin = new Thickness(0, 0, 8, 0), ClipToBounds = true,
                Child = new Image { Source = f, Stretch = Stretch.UniformToFill }
            });
        fotoKutu.Children.Add(fotoSira);
        alt.Children.Add(fotoKutu);
        ic.Children.Add(alt);

        ic.Children.Add(new Border { Height = 1, Background = Ui.Renk("#E6E2DD"), Margin = new Thickness(0, 28, 0, 10) });
        ic.Children.Add(Yazi("Bu tutanak, saha personelinin el terminalinde alınan imza, fotoğraf ve GPS konumuyla elektronik olarak oluşturulmuştur.",
            11, color: gri));
        ic.Children.Add(Yazi($"Çukurova Gönüllü · Raks&Ay Yazılım tarafından şubeye armağandır · Yazdırma: {DateTime.Now:dd.MM.yyyy HH:mm}",
            10, color: gri, margin: new Thickness(0, 4, 0, 0)));

        return new Border { Width = A4Gen, Height = A4Yuk, Background = Brushes.White, Child = kok };
    }

    private static TextBlock Yazi(string metin, double boyut, FontWeight? kalinlik = null, Brush? color = null, Thickness? margin = null) => new()
    {
        Text = metin, FontSize = boyut, FontWeight = kalinlik ?? FontWeights.Normal, Foreground = color ?? Ui.Renk("#1C1B1A"),
        TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Segoe UI"), Margin = margin ?? new Thickness(0)
    };

    private static FrameworkElement Bolum(string baslik)
    {
        var b = Yazi(baslik.ToUpper(Ui.Tr), 11, FontWeights.Bold, Ui.Renk("#B3122B"));
        b.Margin = new Thickness(0, 14, 0, 6);
        return b;
    }

    private static FrameworkElement Satir(string etiket, string deger)
    {
        var d = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
        var e = Yazi(etiket, 13, color: Ui.Renk("#5E5A56"));
        e.Width = 140;
        DockPanel.SetDock(e, Dock.Left);
        d.Children.Add(e);
        d.Children.Add(Yazi(deger, 13, FontWeights.SemiBold));
        return d;
    }
}
