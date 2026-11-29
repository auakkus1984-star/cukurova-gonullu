using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CukurovaGonullu.Masaustu.Controls;

public record GrafikSerisi(string Ad, Brush Renk, IReadOnlyList<double> Degerler);

/// <summary>
/// Kütüphanesiz gruplu çubuk grafik: ince çubuklar, üstü 4px yuvarlak, çubuklar arası 2px boşluk,
/// soluk yatay ızgara, solda ölçek; birden fazla seri varsa üstte açıklama (lejant); her dönemin üzerine gelince ipucu.
/// </summary>
public class CubukGrafik : Canvas
{
    public static readonly Brush Gelir = Dondur(Color.FromRgb(0x1F, 0x6F, 0xB2));   // mavi
    public static readonly Brush Gider = Dondur(Color.FromRgb(0xB3, 0x12, 0x2B));   // Kızılay kırmızısı
    private static readonly Brush Izgara = Dondur(Color.FromRgb(0xEC, 0xE8, 0xE6));
    private static readonly Brush Metin = Dondur(Color.FromRgb(0x1F, 0x1A, 0x1B));
    private static readonly Brush Soluk = Dondur(Color.FromRgb(0x6E, 0x66, 0x68));

    private IReadOnlyList<string> _etiketler = Array.Empty<string>();
    private List<GrafikSerisi> _seriler = new();
    private Func<double, string> _bicim = d => d.ToString("#,##0");

    public CubukGrafik()
    {
        ClipToBounds = true;
        Background = Brushes.Transparent;
        SizeChanged += (_, _) => Ciz(ActualWidth, ActualHeight);
    }

    private static Brush Dondur(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    public void Ayarla(IReadOnlyList<string> etiketler, List<GrafikSerisi> seriler, Func<double, string>? bicim = null)
    {
        _etiketler = etiketler;
        _seriler = seriler;
        if (bicim is not null) _bicim = bicim;
        Ciz(ActualWidth, ActualHeight);
    }

    /// <summary>Kısa para biçimi: 950 ₺, 12,5 B ₺, 1,2 Mn ₺</summary>
    public static string KisaPara(double d)
    {
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var m = Math.Abs(d);
        return m >= 1_000_000 ? (d / 1_000_000).ToString("0.#", tr) + " Mn ₺"
             : m >= 10_000 ? (d / 1_000).ToString("0.#", tr) + " B ₺"
             : d.ToString("#,##0", tr) + " ₺";
    }

    private static double YuvarlakAdim(double max)
    {
        if (max <= 0) return 1;
        var kaba = max / 4;
        var us = Math.Pow(10, Math.Floor(Math.Log10(kaba)));
        var k = kaba / us;
        return (k <= 1 ? 1 : k <= 2 ? 2 : k <= 2.5 ? 2.5 : k <= 5 ? 5 : 10) * us;
    }

    public void Ciz(double en, double boy)
    {
        Children.Clear();
        if (en < 60 || boy < 60 || _etiketler.Count == 0 || _seriler.Count == 0) return;

        var lejant = _seriler.Count > 1;
        double sol = 70, sag = 8, ust = lejant ? 30 : 10, alt = 26;
        var w = en - sol - sag;
        var h = boy - ust - alt;
        var max = _seriler.SelectMany(s => s.Degerler).DefaultIfEmpty(0).Max();
        var adim = YuvarlakAdim(max);
        var tepe = Math.Max(adim, Math.Ceiling(max / adim) * adim);

        // Lejant (2+ seri)
        if (lejant)
        {
            double x = sol;
            foreach (var s in _seriler)
            {
                var kare = new Rectangle { Width = 12, Height = 12, Fill = s.Renk, RadiusX = 2, RadiusY = 2 };
                SetLeft(kare, x); SetTop(kare, 6); Children.Add(kare);
                var t = Yazi(s.Ad, 12.5, Metin);
                SetLeft(t, x + 17); SetTop(t, 3); Children.Add(t);
                t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                x += 17 + t.DesiredSize.Width + 18;
            }
        }

        // Izgara ve ölçek
        for (var v = 0.0; v <= tepe + adim / 2; v += adim)
        {
            var y = ust + h - v / tepe * h;
            var cizgi = new Line { X1 = sol, X2 = sol + w, Y1 = y, Y2 = y, Stroke = Izgara, StrokeThickness = v == 0 ? 1.5 : 1 };
            Children.Add(cizgi);
            var t = Yazi(_bicim(v), 11, Soluk);
            t.Width = sol - 8; t.TextAlignment = TextAlignment.Right;
            SetLeft(t, 0); SetTop(t, y - 8); Children.Add(t);
        }

        // Çubuklar
        var n = _etiketler.Count;
        var grup = w / n;
        var cubuk = Math.Min(30, Math.Max(3, (grup * 0.72 - 2 * (_seriler.Count - 1)) / _seriler.Count));
        var grupGenislik = cubuk * _seriler.Count + 2 * (_seriler.Count - 1);
        var etiketAdimi = Math.Max(1, (int)Math.Ceiling(n / Math.Max(1, w / 56)));
        for (var i = 0; i < n; i++)
        {
            var x0 = sol + i * grup + (grup - grupGenislik) / 2;
            for (var s = 0; s < _seriler.Count; s++)
            {
                var deger = i < _seriler[s].Degerler.Count ? _seriler[s].Degerler[i] : 0;
                if (deger <= 0) continue;
                var bh = Math.Max(2, deger / tepe * h);
                var b = new Border
                {
                    Width = cubuk, Height = bh, Background = _seriler[s].Renk,
                    CornerRadius = new CornerRadius(Math.Min(4, cubuk / 2), Math.Min(4, cubuk / 2), 0, 0),
                };
                SetLeft(b, x0 + s * (cubuk + 2)); SetTop(b, ust + h - bh);
                Children.Add(b);
            }
            if (i % etiketAdimi == 0)
            {
                var t = Yazi(_etiketler[i], 11, Soluk);
                t.Width = grup * etiketAdimi; t.TextAlignment = TextAlignment.Center;
                SetLeft(t, sol + i * grup + grup / 2 - t.Width / 2); SetTop(t, ust + h + 5);
                Children.Add(t);
            }
            // Dokunma/üzerine gelme alanı: çubuktan büyük, tüm dönem sütunu
            var alan = new Rectangle { Width = grup, Height = h, Fill = Brushes.Transparent };
            var ipucu = _etiketler[i] + string.Concat(_seriler.Select(sr =>
                $"\n{sr.Ad}: {_bicim(i < sr.Degerler.Count ? sr.Degerler[i] : 0)}"));
            if (_seriler.Count == 2 && _seriler[0].Ad == "Gelir")
                ipucu += $"\nFark: {_bicim((_seriler[0].Degerler.ElementAtOrDefault(i)) - (_seriler[1].Degerler.ElementAtOrDefault(i)))}";
            alan.ToolTip = ipucu;
            SetLeft(alan, sol + i * grup); SetTop(alan, ust);
            Children.Add(alan);
        }
    }

    private static TextBlock Yazi(string m, double boyut, Brush renk) =>
        new() { Text = m, FontSize = boyut, Foreground = renk, FontFamily = new FontFamily("Segoe UI") };
}
