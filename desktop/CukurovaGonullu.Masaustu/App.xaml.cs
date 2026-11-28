using System.Windows;
using System.Windows.Threading;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += Beklenmeyen;

        // 1) Logolu açılış: sunucuya bağlan
        var acilis = new AcilisPenceresi();
        acilis.Show();
        var baglanti = ApiIstemci.Ornek.SaglikAsync();
        await Task.WhenAll(baglanti, Task.Delay(1400)); // logo biraz görünsün
        acilis.Close();

        // 2) Giriş
        OturumAc(sunucuBagli: baglanti.Result);
    }

    /// <summary>Giriş penceresini açar; başarılıysa ana pencereye geçer. Çıkış yapılınca tekrar çağrılır.</summary>
    public void OturumAc(bool sunucuBagli = true)
    {
        var giris = new GirisPenceresi(sunucuBagli);
        if (giris.ShowDialog() != true)
        {
            Shutdown();
            return;
        }

        var ben = ApiIstemci.Ornek.Ben!;
        if (ben.Rol == "SahaPersoneli")
        {
            Ui.Bilgi("Masaüstü programı şube ofisi içindir. Saha görevleriniz için telefondaki Çukurova Gönüllü uygulamasını kullanın.");
            ApiIstemci.Ornek.Cikis();
            OturumAc();
            return;
        }
        if (ben.SifreDegismeli)
        {
            var sifre = new SifreDegistirPenceresi(zorunlu: true);
            if (sifre.ShowDialog() != true)
            {
                Shutdown();
                return;
            }
            ben.SifreDegismeli = false;
        }

        var ana = new AnaPencere();
        MainWindow = ana;
        ana.Show();
    }

    private void Beklenmeyen(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Ui.Hata(e.Exception);
        e.Handled = true;
    }
}
