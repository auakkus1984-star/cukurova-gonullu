using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Gelir, gider veya hesaplar arası virman kaydı.</summary>
public partial class MaliKayitPenceresi : Window
{
    private readonly string _tur;
    private readonly MaliKayitBilgi? _mevcut;

    public MaliKayitPenceresi(string tur, List<MaliHesapBilgi> hesaplar, List<MaliKategoriBilgi> kalemler, MaliKayitBilgi? mevcut = null)
    {
        InitializeComponent();
        _tur = tur;
        _mevcut = mevcut;
        var aktifHesaplar = hesaplar.Where(h => h.Aktif || h.Id == mevcut?.HesapId || h.Id == mevcut?.KarsiHesapId).ToList();
        Hesap.ItemsSource = aktifHesaplar;
        KarsiHesap.ItemsSource = aktifHesaplar;
        Kalem.ItemsSource = kalemler.Where(k => k.Tur == tur && (k.Aktif || k.Id == mevcut?.KategoriId)).ToList();

        Title = BaslikYazisi.Text = (mevcut is null ? "" : "Düzenle · ") + tur switch
        {
            "Gelir" => "Gelir (para girişi)", "Gider" => "Gider (ödeme)", _ => "Virman (hesaplar arası aktarım)",
        };
        AltYazi.Text = tur switch
        {
            "Gelir" => "Bağış için makbuz kesmek isterseniz Bağış makbuzları sekmesini kullanın; kayıt otomatik oluşur.",
            "Gider" => "Faturayı veya dekontu kaydettikten sonra 'Belge ekle' ile taratıp ekleyebilirsiniz.",
            _ => "Ör. kasadaki nakdin bankaya yatırılması. Gelir/gider sayılmaz, yalnızca bakiyeleri değiştirir.",
        };
        HesapEtiketi.Text = tur == "Virman" ? "Paranın çıktığı hesap" : tur == "Gelir" ? "Paranın girdiği hesap" : "Ödemenin yapıldığı hesap";
        KarsiTarafEtiketi.Text = tur == "Gelir" ? "Kimden alındı" : tur == "Gider" ? "Kime ödendi" : "Kimden / kime";
        KarsiHesapAlani.Visibility = tur == "Virman" ? Visibility.Visible : Visibility.Collapsed;
        KalemAlani.Visibility = tur == "Virman" ? Visibility.Collapsed : Visibility.Visible;
        KalemEtiketi.Text = tur == "Gelir" ? "Gelir kalemi" : "Gider kalemi";

        if (mevcut is null)
        {
            Tarih.SelectedDate = DateTime.Today;
            Hesap.SelectedItem = aktifHesaplar.FirstOrDefault(h => h.Tur == "Kasa") ?? aktifHesaplar.FirstOrDefault();
            if (tur == "Virman") KarsiHesap.SelectedItem = aktifHesaplar.FirstOrDefault(h => h.Tur == "Banka");
        }
        else
        {
            Tarih.SelectedDate = mevcut.Tarih.ToDateTime(TimeOnly.MinValue);
            Tutar.Text = mevcut.Tutar.ToString("0.00", Etiket.Tr);
            Hesap.SelectedItem = aktifHesaplar.FirstOrDefault(h => h.Id == mevcut.HesapId);
            KarsiHesap.SelectedItem = aktifHesaplar.FirstOrDefault(h => h.Id == mevcut.KarsiHesapId);
            Kalem.SelectedItem = ((List<MaliKategoriBilgi>)Kalem.ItemsSource).FirstOrDefault(k => k.Id == mevcut.KategoriId);
            Aciklama.Text = mevcut.Aciklama;
            KarsiTaraf.Text = mevcut.KarsiTaraf ?? "";
            BelgeNo.Text = mevcut.BelgeNo ?? "";
        }
        Loaded += (_, _) => Tutar.Focus();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (!Para.Coz(Tutar.Text, out var tutar) || tutar <= 0) { Ui.Bilgi("Geçerli bir tutar yazın (ör. 1.250,00)."); return; }
        if (Hesap.SelectedItem is not MaliHesapBilgi h) { Ui.Bilgi("Hesap seçin."); return; }
        var karsi = KarsiHesap.SelectedItem as MaliHesapBilgi;
        if (_tur == "Virman" && (karsi is null || karsi.Id == h.Id)) { Ui.Bilgi("Paranın gideceği farklı bir hesap seçin."); return; }
        if (_tur != "Virman" && Kalem.SelectedItem is null && !Ui.Onay("Kalem seçmediniz. Kayıt 'sınıflandırılmamış' olarak raporlara girecek. Devam edilsin mi?")) return;
        if (string.IsNullOrWhiteSpace(Aciklama.Text)) { Ui.Bilgi("Kısa bir açıklama yazın."); return; }
        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.MaliKayitKaydetAsync(_mevcut?.Id, new
            {
                tarih = DateOnly.FromDateTime(Tarih.SelectedDate ?? DateTime.Today),
                tur = _tur,
                hesapId = h.Id,
                karsiHesapId = _tur == "Virman" ? karsi?.Id : null,
                kategoriId = _tur == "Virman" ? null : (Kalem.SelectedItem as MaliKategoriBilgi)?.Id,
                tutar,
                aciklama = Aciklama.Text.Trim(),
                belgeNo = BelgeNo.Text,
                karsiTaraf = KarsiTaraf.Text,
                bagisciId = _mevcut?.BagisciId,
                uyeId = _mevcut?.UyeId,
            });
            DialogResult = true;
        });
    }
}
