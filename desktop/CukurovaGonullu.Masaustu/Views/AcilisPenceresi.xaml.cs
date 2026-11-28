using System.Reflection;
using System.Windows;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Views;

public partial class AcilisPenceresi : Window
{
    public AcilisPenceresi()
    {
        InitializeComponent();
        var adres = new Uri(ApiIstemci.Ornek.Ayarlar.Sunucu).Host;
        DurumYazisi.Text = $"Sunucuya bağlanılıyor… {adres}";
        SurumYazisi.Text = "Sürüm " + Surum.Metin;
    }
}

public static class Surum
{
    public static string Metin
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v is null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}
