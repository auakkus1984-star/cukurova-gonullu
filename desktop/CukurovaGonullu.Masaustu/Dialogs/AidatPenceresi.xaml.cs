using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class AidatPenceresi : Window
{
    private readonly AidatUye _uye;
    private readonly int _yil;

    public AidatPenceresi(AidatUye uye, int yil, decimal onerilen, List<MaliHesapBilgi> hesaplar)
    {
        InitializeComponent();
        _uye = uye;
        _yil = yil;
        BaslikYazisi.Text = uye.AdSoyad;
        AltYazi.Text = $"{yil} yılı üye aidatı" + (uye.Odenen > 0 ? $" · daha önce ödenen {Para.Yaz(uye.Odenen)}" : "");
        Tutar.Text = onerilen > 0 ? onerilen.ToString("#,##0.00", Etiket.Tr) : "";
        Tarih.SelectedDate = DateTime.Today;
        var aktif = hesaplar.Where(h => h.Aktif).ToList();
        Hesap.ItemsSource = aktif;
        Hesap.SelectedItem = aktif.FirstOrDefault(h => h.Tur == "Kasa") ?? aktif.FirstOrDefault();
        Odeme.SelectionChanged += (_, _) =>
        {
            var tur = (string)((ComboBoxItem)Odeme.SelectedItem).Tag == "Nakit" ? "Kasa" : "Banka";
            if (aktif.FirstOrDefault(h => h.Tur == tur) is { } uygun) Hesap.SelectedItem = uygun;
        };
        Loaded += (_, _) => { Tutar.Focus(); Tutar.SelectAll(); };
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (!Para.Coz(Tutar.Text, out var tutar) || tutar <= 0) { Ui.Bilgi("Geçerli bir tutar yazın."); return; }
        if (Hesap.SelectedItem is not MaliHesapBilgi h) { Ui.Bilgi("Hesap seçin."); return; }
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.AidatTahsilAsync(new
            {
                uyeId = _uye.UyeId, yil = _yil, tutar,
                odemeTarihi = DateOnly.FromDateTime(Tarih.SelectedDate ?? DateTime.Today),
                odemeSekli = (string)((ComboBoxItem)Odeme.SelectedItem).Tag,
                hesapId = h.Id,
            });
            DialogResult = true;
        });
    }
}
