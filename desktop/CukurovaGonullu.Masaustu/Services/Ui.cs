using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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
}
