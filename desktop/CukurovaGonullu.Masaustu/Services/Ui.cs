using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Services;

/// <summary>Ekranlarda ortak kullanılan küçük yardımcılar.</summary>
public static class Ui
{
    public const string Baslik = "Çukurova Gönüllü";
    public static readonly CultureInfo Tr = new("tr-TR");

    public static void Hata(Exception ex)
    {
        var mesaj = ex is ApiHatasi ? ex.Message : "Beklenmeyen bir hata oluştu:\n" + ex.Message;
        var sahip = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
        if (sahip is not null) MessageBox.Show(sahip, mesaj, Baslik, MessageBoxButton.OK, MessageBoxImage.Warning);
        else MessageBox.Show(mesaj, Baslik, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static void Bilgi(string mesaj) =>
        MessageBox.Show(mesaj, Baslik, MessageBoxButton.OK, MessageBoxImage.Information);

    public static bool Onay(string mesaj) =>
        MessageBox.Show(mesaj, Baslik, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>İşlem sürerken butonu kilitler, hata olursa gösterir.</summary>
    public static async Task Calistir(Button? buton, Func<Task> is_)
    {
        if (buton is not null) buton.IsEnabled = false;
        try { await is_(); }
        catch (Exception ex) { Hata(ex); }
        finally { if (buton is not null) buton.IsEnabled = true; }
    }

    public static bool Ondalik(string? metin, out decimal deger) =>
        decimal.TryParse((metin ?? "").Trim().Replace('.', ','), NumberStyles.Number, Tr, out deger);

    public static void HaritadaAc(double enlem, double boylam) =>
        Process.Start(new ProcessStartInfo($"https://www.google.com/maps?q={enlem.ToString(CultureInfo.InvariantCulture)},{boylam.ToString(CultureInfo.InvariantCulture)}") { UseShellExecute = true });

    /// <summary>Taranmış belge seçtirir (PDF/JPG/PNG).</summary>
    public static string? TaramaSec()
    {
        var d = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Islak imzalı taramayı seçin",
            Filter = "Taranmış belge (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png"
        };
        return d.ShowDialog() == true ? d.FileName : null;
    }

    /// <summary>İndirilen dosyayı geçici klasöre yazıp varsayılan programla açar.</summary>
    public static void DosyaAc(byte[] veri, string ad)
    {
        var uzanti = veri.Length > 4 && veri[0] == 0x25 && veri[1] == 0x50 ? ".pdf"
            : veri.Length > 4 && veri[0] == 0x89 && veri[1] == 0x50 ? ".png" : ".jpg";
        var yol = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"CukurovaGonullu_{ad}{uzanti}");
        System.IO.File.WriteAllBytes(yol, veri);
        Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
    }

    public static SolidColorBrush Renk(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    /// <summary>Ad soyaddan baş harfler (fotoğrafı olmayanlar için).</summary>
    public static string Basharfler(string? ad)
    {
        var p = (ad ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length == 0 ? "?" : (p[0][..1] + (p.Length > 1 ? p[^1][..1] : "")).ToUpper(Tr);
    }

    /// <summary>Bilgisayardan profil fotoğrafı seçtirir; ortadan kare kırpıp küçültülmüş JPEG döndürür.</summary>
    public static byte[]? FotoSec()
    {
        var d = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Profil fotoğrafı seçin",
            Filter = "Fotoğraf (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };
        if (d.ShowDialog() != true) return null;
        try { return KareJpeg(System.IO.File.ReadAllBytes(d.FileName), 600); }
        catch (Exception ex) { Hata(new ApiHatasi("Fotoğraf açılamadı: " + ex.Message)); return null; }
    }

    public static byte[] KareJpeg(byte[] veri, int boyut)
    {
        BitmapSource kaynak;
        int donus = 0;
        using (var ms = new System.IO.MemoryStream(veri))
        {
            var kare = BitmapFrame.Create(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            kaynak = kare;
            try
            {
                if (kare.Metadata is BitmapMetadata md && md.ContainsQuery("System.Photo.Orientation")
                    && md.GetQuery("System.Photo.Orientation") is ushort o)
                    donus = o switch { 3 => 180, 6 => 90, 8 => 270, _ => 0 };
            }
            catch { /* bilgi yoksa döndürme */ }
        }
        if (donus != 0) kaynak = new TransformedBitmap(kaynak, new RotateTransform(donus));

        int en = kaynak.PixelWidth, boy = kaynak.PixelHeight, k = Math.Min(en, boy);
        BitmapSource son = new CroppedBitmap(kaynak, new Int32Rect((en - k) / 2, (boy - k) / 2, k, k));
        var olcek = Math.Min(1.0, (double)boyut / k);
        if (olcek < 1) son = new TransformedBitmap(son, new ScaleTransform(olcek, olcek));

        var enc = new JpegBitmapEncoder { QualityLevel = 88 };
        enc.Frames.Add(BitmapFrame.Create(son));
        using var cikis = new System.IO.MemoryStream();
        enc.Save(cikis);
        return cikis.ToArray();
    }

    /// <summary>Vesikalık için: döndürmeyi düzeltir, en uzun kenarı 800 px olacak şekilde küçültür (kırpmaz).</summary>
    public static byte[] VesikalikJpeg(byte[] veri)
    {
        BitmapSource kaynak;
        int donus = 0;
        using (var ms = new System.IO.MemoryStream(veri))
        {
            var kare = BitmapFrame.Create(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            kaynak = kare;
            try
            {
                if (kare.Metadata is BitmapMetadata md && md.ContainsQuery("System.Photo.Orientation")
                    && md.GetQuery("System.Photo.Orientation") is ushort o)
                    donus = o switch { 3 => 180, 6 => 90, 8 => 270, _ => 0 };
            }
            catch { /* bilgi yoksa döndürme */ }
        }
        if (donus != 0) kaynak = new TransformedBitmap(kaynak, new RotateTransform(donus));
        var olcek = Math.Min(1.0, 800.0 / Math.Max(kaynak.PixelWidth, kaynak.PixelHeight));
        if (olcek < 1) kaynak = new TransformedBitmap(kaynak, new ScaleTransform(olcek, olcek));
        var enc = new JpegBitmapEncoder { QualityLevel = 88 };
        enc.Frames.Add(BitmapFrame.Create(kaynak));
        using var cikis = new System.IO.MemoryStream();
        enc.Save(cikis);
        return cikis.ToArray();
    }

    public static ImageSource Resim(byte[] veri)
    {
        var b = new BitmapImage();
        using var ms = new System.IO.MemoryStream(veri);
        b.BeginInit();
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.StreamSource = ms;
        b.EndInit();
        b.Freeze();
        return b;
    }

    /// <summary>Yuvarlak avatar: fotoğraf varsa onu, yoksa baş harfleri gösterir.</summary>
    public static async Task AvatarGosterAsync(System.Windows.Shapes.Ellipse daire, TextBlock harf, KullaniciBilgi k, string zeminRengi = "#B3122B")
    {
        harf.Text = Basharfler(k.AdSoyad);
        daire.Fill = Renk(zeminRengi);
        harf.Visibility = Visibility.Visible;
        if (!k.FotoVar) return;
        try
        {
            var veri = await ApiIstemci.Ornek.FotoAsync(k.Id);
            if (veri is null) return;
            daire.Fill = new ImageBrush(Resim(veri)) { Stretch = Stretch.UniformToFill };
            harf.Visibility = Visibility.Collapsed;
        }
        catch { /* fotoğraf yüklenemezse baş harfler kalır */ }
    }
}
