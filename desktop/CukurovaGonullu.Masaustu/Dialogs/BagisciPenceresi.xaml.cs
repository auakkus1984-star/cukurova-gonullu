using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class BagisciPenceresi : Window
{
    private readonly Bagisci? _mevcut;
    public Bagisci? Kaydedilen { get; private set; }

    public BagisciPenceresi(Bagisci? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni bağışçı" : mevcut.Ad;
        if (mevcut is not null)
        {
            Ad.Text = mevcut.Ad;
            KurumMu.IsChecked = mevcut.KurumMu;
            Telefon.Text = mevcut.Telefon ?? "";
            Eposta.Text = mevcut.Eposta ?? "";
            Notlar.Text = mevcut.Notlar ?? "";
        }
        Loaded += (_, _) => Ad.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Ad.Text)) { Ui.Bilgi("Bağışçı adını yazın."); return; }
        static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var b = new Bagisci
        {
            Id = _mevcut?.Id ?? Guid.Empty, Ad = Ad.Text.Trim(), KurumMu = KurumMu.IsChecked == true,
            Telefon = Bos(Telefon.Text), Eposta = Bos(Eposta.Text), Notlar = Bos(Notlar.Text), Aktif = true,
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            Kaydedilen = await ApiIstemci.Ornek.BagisciKaydetAsync(b);
            DialogResult = true;
        });
    }
}
