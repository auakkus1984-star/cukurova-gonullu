using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class HesapPenceresi : Window
{
    private readonly MaliHesapBilgi? _mevcut;

    public HesapPenceresi(MaliHesapBilgi? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni kasa / banka hesabı" : mevcut.Ad;
        AcilisTarihi.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
        if (mevcut is not null)
        {
            Ad.Text = mevcut.Ad;
            Tur.SelectedIndex = mevcut.Tur == "Banka" ? 1 : 0;
            BankaAdi.Text = mevcut.BankaAdi ?? "";
            Iban.Text = mevcut.Iban ?? "";
            Acilis.Text = mevcut.AcilisBakiyesi.ToString("#,##0.00", Etiket.Tr);
            AcilisTarihi.SelectedDate = mevcut.AcilisTarihi.ToDateTime(TimeOnly.MinValue);
            Aktif.IsChecked = mevcut.Aktif;
        }
        Loaded += (_, _) => Ad.Focus();
    }

    private void Tur_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BankaAlani is null) return;
        BankaAlani.Visibility = Tur.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Ad.Text)) { Ui.Bilgi("Hesap adını yazın."); return; }
        if (!Para.Coz(Acilis.Text, out var acilis)) { Ui.Bilgi("Açılış bakiyesini sayı olarak yazın (ör. 12.500,00)."); return; }
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.MaliHesapKaydetAsync(_mevcut?.Id, new
            {
                ad = Ad.Text.Trim(),
                tur = (string)((ComboBoxItem)Tur.SelectedItem).Tag,
                bankaAdi = BankaAdi.Text,
                iban = Iban.Text,
                acilisBakiyesi = acilis,
                acilisTarihi = DateOnly.FromDateTime(AcilisTarihi.SelectedDate ?? new DateTime(DateTime.Today.Year, 1, 1)),
                aktif = Aktif.IsChecked == true,
            });
            DialogResult = true;
        });
    }
}
