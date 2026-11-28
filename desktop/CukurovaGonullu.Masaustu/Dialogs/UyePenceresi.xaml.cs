using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class UyePenceresi : Window
{
    private readonly Uye? _mevcut;

    public UyePenceresi(Uye? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni üye" : mevcut.AdSoyad;
        // Gönüllü toplantısı hazırunu sistemdeki gönüllülerden dolar; burada kurullar seçilir
        foreach (var (kod, ad) in Toplanti_.Turler.Where(t => t.Kod != "Gonullu"))
            KurulKutulari.Children.Add(new CheckBox
            {
                Content = ad, Tag = kod, Margin = new Thickness(0, 3, 0, 3),
                IsChecked = mevcut?.Kurullar.Contains(kod) ?? kod == "GenelKurul"
            });
        if (mevcut is not null)
        {
            AdSoyad.Text = mevcut.AdSoyad;
            UyeNo.Text = mevcut.UyeNo ?? "";
            Unvan.Text = mevcut.Unvan ?? "";
            Telefon.Text = mevcut.Telefon ?? "";
            Eposta.Text = mevcut.Eposta ?? "";
        }
        Loaded += (_, _) => AdSoyad.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AdSoyad.Text)) { Ui.Bilgi("Ad soyad yazın."); return; }
        static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var u = new Uye
        {
            Id = _mevcut?.Id ?? Guid.Empty, AdSoyad = AdSoyad.Text.Trim(), UyeNo = Bos(UyeNo.Text), Unvan = Bos(Unvan.Text),
            Telefon = Bos(Telefon.Text), Eposta = Bos(Eposta.Text), Aktif = true,
            Kurullar = KurulKutulari.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList(),
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.UyeKaydetAsync(u);
            DialogResult = true;
        });
    }
}
