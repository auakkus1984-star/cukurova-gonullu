using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class SaatPenceresi : Window
{
    public SaatPenceresi(List<SaatSatiri> kisiler, SaatSatiri? secili)
    {
        InitializeComponent();
        Kisi.ItemsSource = kisiler.OrderBy(k => k.AdSoyad).ToList();
        Kisi.SelectedItem = secili;
        Tarih.SelectedDate = DateTime.Today;
        Loaded += (_, _) => (secili is null ? (UIElement)Kisi : Saat).Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (Kisi.SelectedItem is not SaatSatiri k) { Ui.Bilgi("Gönüllüyü listeden seçin."); return; }
        if (!Para.Coz(Saat.Text, out var saat) || saat <= 0 || saat > 24) { Ui.Bilgi("Süreyi saat olarak yazın (ör. 2 veya 1,5)."); return; }
        if (string.IsNullOrWhiteSpace(Aciklama.Text)) { Ui.Bilgi("Ne yapıldığını kısaca yazın."); return; }
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.SaatEkleAsync(new
            {
                kullaniciId = k.KullaniciId,
                tarih = DateOnly.FromDateTime(Tarih.SelectedDate ?? DateTime.Today),
                saat,
                tur = Tur.Text,
                aciklama = Aciklama.Text.Trim(),
            });
            DialogResult = true;
        });
    }
}
