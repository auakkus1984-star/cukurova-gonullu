using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class UrunPenceresi : Window
{
    private readonly Urun? _mevcut;

    public UrunPenceresi(Urun? mevcut)
    {
        InitializeComponent();
        _mevcut = mevcut;
        Title = BaslikYazisi.Text = mevcut is null ? "Yeni ürün" : "Ürünü düzenle";
        if (mevcut is not null)
        {
            Ad.Text = mevcut.Ad;
            Birim.Text = mevcut.Birim;
            Kritik.Text = mevcut.KritikSeviye.ToString("0.##", Ui.Tr);
            Barkod.Text = mevcut.Barkod ?? "";
            Skt.SelectedDate = mevcut.SonKullanmaTarihi?.ToDateTime(TimeOnly.MinValue);
            Aktif.IsChecked = mevcut.Aktif;
        }
        else Birim.Text = "adet";
        Loaded += (_, _) => Ad.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Ad.Text)) { Ui.Bilgi("Ürün adını yazın."); return; }
        if (!Ui.Ondalik(Kritik.Text, out var kritik) || kritik < 0) { Ui.Bilgi("Kritik seviye geçerli bir sayı olmalı."); return; }

        var u = new Urun
        {
            Id = _mevcut?.Id ?? Guid.Empty,
            Ad = Ad.Text.Trim(),
            Birim = string.IsNullOrWhiteSpace(Birim.Text) ? "adet" : Birim.Text.Trim(),
            Barkod = Barkod.Text.Trim(),
            KritikSeviye = kritik,
            SonKullanmaTarihi = Skt.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null,
            Aktif = Aktif.IsChecked == true,
        };
        await Ui.Calistir(KaydetButonu, async () =>
        {
            if (_mevcut is null) await ApiIstemci.Ornek.UrunEkleAsync(u);
            else await ApiIstemci.Ornek.UrunGuncelleAsync(u);
            DialogResult = true;
        });
    }
}
