using System.Windows;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Views;

public partial class SifreDegistirPenceresi : Window
{
    public SifreDegistirPenceresi(bool zorunlu)
    {
        InitializeComponent();
        if (zorunlu)
        {
            AciklamaYazisi.Text = "İlk girişiniz veya şifreniz sıfırlandı. Devam etmek için kendinize ait yeni bir şifre belirleyin (en az 8 karakter).";
            VazgecButonu.Content = "Çıkış";
        }
        Loaded += (_, _) => Eski.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        HataYazisi.Visibility = Visibility.Collapsed;
        string? hata = null;
        if (Yeni.Password.Length < 8) hata = "Yeni şifre en az 8 karakter olmalı.";
        else if (Yeni.Password != Tekrar.Password) hata = "Yeni şifreler birbiriyle aynı değil.";
        else if (Yeni.Password == Eski.Password) hata = "Yeni şifre eskisiyle aynı olamaz.";
        if (hata is not null)
        {
            HataYazisi.Text = hata;
            HataYazisi.Visibility = Visibility.Visible;
            return;
        }

        KaydetButonu.IsEnabled = false;
        try
        {
            await ApiIstemci.Ornek.SifreDegistirAsync(Eski.Password, Yeni.Password);
            Ui.Bilgi("Şifreniz değiştirildi.");
            DialogResult = true;
        }
        catch (ApiHatasi ex)
        {
            HataYazisi.Text = ex.Message;
            HataYazisi.Visibility = Visibility.Visible;
        }
        finally { KaydetButonu.IsEnabled = true; }
    }
}
