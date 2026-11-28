using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class HanePenceresi : Window
{
    private readonly Hane? _mevcut;

    public HanePenceresi(Hane? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni hane" : $"Hane {mevcut.DosyaNo}";
        if (mevcut is not null)
        {
            DosyaNo.Text = mevcut.DosyaNo;
            KisiSayisi.Text = mevcut.KisiSayisi.ToString();
            AdSoyad.Text = mevcut.BasvuranAdSoyad;
            Telefon.Text = mevcut.Telefon ?? "";
            Mahalle.Text = mevcut.Mahalle ?? "";
            Ilce.Text = mevcut.Ilce ?? "";
            Adres.Text = mevcut.Adres;
            Notlar.Text = mevcut.Notlar ?? "";
            Aktif.IsChecked = mevcut.Aktif;
        }
        Loaded += (_, _) => DosyaNo.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        var eksik = new List<string>();
        if (string.IsNullOrWhiteSpace(DosyaNo.Text)) eksik.Add("dosya no");
        if (string.IsNullOrWhiteSpace(AdSoyad.Text)) eksik.Add("başvuran ad soyad");
        if (string.IsNullOrWhiteSpace(Adres.Text)) eksik.Add("adres");
        if (!int.TryParse(KisiSayisi.Text.Trim(), out var kisi) || kisi < 1) eksik.Add("geçerli kişi sayısı");
        if (eksik.Count > 0) { Ui.Bilgi("Eksik: " + string.Join(", ", eksik) + "."); return; }

        static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var h = new Hane
        {
            Id = _mevcut?.Id ?? Guid.Empty,
            DosyaNo = DosyaNo.Text.Trim(), BasvuranAdSoyad = AdSoyad.Text.Trim(), Telefon = Bos(Telefon.Text),
            Adres = Adres.Text.Trim(), Mahalle = Bos(Mahalle.Text), Ilce = Bos(Ilce.Text), KisiSayisi = kisi,
            Notlar = Bos(Notlar.Text), Enlem = _mevcut?.Enlem, Boylam = _mevcut?.Boylam, Aktif = Aktif.IsChecked == true,
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            if (_mevcut is null) await ApiIstemci.Ornek.HaneEkleAsync(h);
            else await ApiIstemci.Ornek.HaneGuncelleAsync(h);
            DialogResult = true;
        });
    }
}
