using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class MakbuzPenceresi : Window
{
    public MakbuzBilgi? Kesilen { get; private set; }

    public MakbuzPenceresi(List<MaliHesapBilgi> hesaplar)
    {
        InitializeComponent();
        Tarih.SelectedDate = DateTime.Today;
        var aktif = hesaplar.Where(h => h.Aktif).ToList();
        Hesap.ItemsSource = aktif;
        Hesap.SelectedItem = aktif.FirstOrDefault(h => h.Tur == "Kasa") ?? aktif.FirstOrDefault();
        Odeme.SelectionChanged += (_, _) =>
        {
            var tur = (string)((ComboBoxItem)Odeme.SelectedItem).Tag == "Nakit" ? "Kasa" : "Banka";
            if (aktif.FirstOrDefault(h => h.Tur == tur) is { } uygun) Hesap.SelectedItem = uygun;
        };
        Loaded += async (_, _) =>
        {
            try { Bagisci.ItemsSource = await ApiIstemci.Ornek.MaliBagiscilarAsync(); } catch { /* liste gelmezse elle yazılır */ }
            Tutar.Focus();
        };
    }

    private void Tutar_TextChanged(object sender, TextChangedEventArgs e) =>
        YaziIle.Text = Para.Coz(Tutar.Text, out var t) && t > 0 ? "Yalnız: " + Para.YaziIle(t) : "";

    private void Bagisci_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Bagisci.SelectedItem is not BagisciKisa b) return;
        KurumMu.IsChecked = b.KurumMu;
        if (string.IsNullOrWhiteSpace(Telefon.Text)) Telefon.Text = b.Telefon ?? "";
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (!Para.Coz(Tutar.Text, out var tutar) || tutar <= 0) { Ui.Bilgi("Geçerli bir tutar yazın."); return; }
        var ad = Bagisci.Text.Trim();
        if (ad.Length < 2) { Ui.Bilgi("Bağışçının adını yazın."); return; }
        if (Hesap.SelectedItem is not MaliHesapBilgi h) { Ui.Bilgi("Paranın girdiği hesabı seçin."); return; }
        var secili = Bagisci.SelectedItem as BagisciKisa;
        if (secili is not null && secili.Ad != ad) secili = null; // isim elle değiştirildiyse yeni bağışçı
        await Ui.Calistir(KaydetButonu, async () =>
        {
            Kesilen = await ApiIstemci.Ornek.MakbuzKesAsync(new
            {
                tarih = DateOnly.FromDateTime(Tarih.SelectedDate ?? DateTime.Today),
                bagisciAdi = ad,
                kurumMu = KurumMu.IsChecked == true,
                kimlikNo = KimlikNo.Text.Trim(),
                adres = Adres.Text,
                telefon = Telefon.Text,
                tutar,
                odemeSekli = (string)((ComboBoxItem)Odeme.SelectedItem).Tag,
                aciklama = Aciklama.Text,
                hesapId = h.Id,
                bagisciId = secili?.Id,
            });
            if (Yazdir.IsChecked == true) MakbuzCiktisi.Yazdir(Kesilen);
            DialogResult = true;
        });
    }
}
