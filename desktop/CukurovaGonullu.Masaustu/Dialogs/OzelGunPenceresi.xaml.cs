using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class OzelGunPenceresi : Window
{
    private readonly OzelGun? _mevcut;

    public OzelGunPenceresi(OzelGun? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni özel gün" : mevcut.Ad;
        Muhatap.ItemsSource = Yazi_.Muhataplar;
        Muhatap.Text = mevcut?.Muhatap ?? "ÇUKUROVA KAYMAKAMLIĞINA";
        Etkinlik.Text = mevcut?.Etkinlik ?? "stant açılması ve tanıtım / kan bağışı etkinliği düzenlenmesi";
        if (mevcut is not null)
        {
            Ad.Text = mevcut.Ad;
            Gun.Text = mevcut.Gun.ToString();
            Ay.Text = mevcut.Ay.ToString();
            Sure.Text = mevcut.SureGun.ToString();
            Yil.Text = mevcut.Yil?.ToString() ?? "";
            KacGunOnce.Text = mevcut.KacGunOnce.ToString();
            Yer.Text = mevcut.Yer ?? "";
            Aktif.IsChecked = mevcut.Aktif;
        }
        Loaded += (_, _) => Ad.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Ad.Text)) { Ui.Bilgi("Özel günün adını yazın."); return; }
        if (!int.TryParse(Gun.Text, out var gun) || !int.TryParse(Ay.Text, out var ay) || ay is < 1 or > 12 || gun is < 1 or > 31)
        { Ui.Bilgi("Gün ve ayı sayı olarak yazın (ör. 29 ve 10)."); return; }
        int.TryParse(Sure.Text, out var sure);
        int.TryParse(KacGunOnce.Text, out var once);
        int? yil = int.TryParse(Yil.Text, out var y) ? y : null;

        var g = new OzelGun
        {
            Id = _mevcut?.Id ?? Guid.Empty, Ad = Ad.Text.Trim(), Gun = gun, Ay = ay, SureGun = Math.Max(1, sure), Yil = yil,
            KacGunOnce = once <= 0 ? 21 : once, Muhatap = Muhatap.Text.Trim(), Etkinlik = Etkinlik.Text.Trim(),
            Yer = string.IsNullOrWhiteSpace(Yer.Text) ? null : Yer.Text.Trim(), Aktif = Aktif.IsChecked == true,
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.OzelGunKaydetAsync(g);
            DialogResult = true;
        });
    }
}
