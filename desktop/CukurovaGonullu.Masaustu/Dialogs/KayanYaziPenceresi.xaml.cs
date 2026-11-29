using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class KayanYaziPenceresi : Window
{
    private const string VarsayilanMetin =
        "🩸 İyi ki varsın **KAN** dostum, **SENİNLE TAMAMLANDIK…** Aramıza hoş geldin! ❤️ — **Yıldıray ÖZBEK**, Türk Kızılay Adana Çukurova Şube Başkanı";

    public KayanYaziPenceresi()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            try
            {
                var a = await ApiIstemci.Ornek.KayanYaziAsync();
                Metin.Text = a.Metin;
                Aktif.IsChecked = a.Aktif;
            }
            catch (Exception ex) { Ui.Hata(ex); }
            Metin.Focus();
        };
    }

    private void Metin_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        Onizleme.Inlines.Clear();
        // **kalın** işaretlerini önizlemede kalın göster
        var parcalar = Regex.Split(Metin.Text, @"\*\*(.+?)\*\*");
        for (var i = 0; i < parcalar.Length; i++)
            Onizleme.Inlines.Add(i % 2 == 1 ? new Bold(new Run(parcalar[i])) : new Run(parcalar[i]));
    }

    private void Varsayilan_Click(object sender, RoutedEventArgs e) => Metin.Text = VarsayilanMetin;

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.KayanYaziKaydetAsync(Metin.Text.Trim(), Aktif.IsChecked == true);
            Ui.Bilgi("Kayan yazı kaydedildi. Telefonlarda birkaç saniye içinde görünecek.");
            DialogResult = true;
        });
    }
}
