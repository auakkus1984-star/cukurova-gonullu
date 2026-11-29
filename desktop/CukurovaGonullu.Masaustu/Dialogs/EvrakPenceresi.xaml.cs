using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Gelen veya giden evrak: kayıt, havale, ekler ve cevap bağlantısı.</summary>
public partial class EvrakPenceresi : Window
{
    private static readonly string[] Kurumlar =
    {
        "ADANA VALİLİĞİ", "ÇUKUROVA KAYMAKAMLIĞI", "ÇUKUROVA BELEDİYE BAŞKANLIĞI", "ADANA BÜYÜKŞEHİR BELEDİYE BAŞKANLIĞI",
        "ADANA İL SAĞLIK MÜDÜRLÜĞÜ", "ADANA İL MİLLİ EĞİTİM MÜDÜRLÜĞÜ", "ÇUKUROVA İLÇE MİLLİ EĞİTİM MÜDÜRLÜĞÜ",
        "ADANA İL AFET VE ACİL DURUM MÜDÜRLÜĞÜ (AFAD)", "ADANA İL EMNİYET MÜDÜRLÜĞÜ", "ADANA İL JANDARMA KOMUTANLIĞI",
        "ÇUKUROVA İLÇE MÜFTÜLÜĞÜ", "ADANA SOSYAL YARDIMLAŞMA VE DAYANIŞMA VAKFI",
        "TÜRK KIZILAY GENEL MÜDÜRLÜĞÜ", "TÜRK KIZILAY ADANA KAN BAĞIŞ MERKEZİ", "TÜRK KIZILAY ADANA ŞUBESİ",
    };
    private static readonly string[] TeslimSekilleri = { "Elden", "Posta", "KEP", "E-posta", "Kargo", "Faks" };

    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly string _yon;
    private EvrakDetay? _detay;
    private Guid? _ilgiliId;

    /// <summary>Yeni evrak.</summary>
    public EvrakPenceresi(string yon, EvrakBilgi? cevapVerilen = null)
    {
        InitializeComponent();
        _yon = yon;
        Hazirla();
        if (cevapVerilen is not null)
        {
            _ilgiliId = cevapVerilen.Id;
            Kurum.Text = cevapVerilen.Kurum;
            Konu.Text = cevapVerilen.Konu;
            IlgiliYazisi.Text = $"İlgi: {cevapVerilen.KayitNo} sayılı gelen evraka cevaptır. Kaydedince o evrak \"Cevaplandı\" olur.";
            IlgiliYazisi.Visibility = Visibility.Visible;
        }
        Loaded += (_, _) => Kurum.Focus();
    }

    /// <summary>Kayıtlı evrakı aç.</summary>
    public EvrakPenceresi(Guid id)
    {
        InitializeComponent();
        _yon = "Gelen";
        Hazirla();
        Loaded += async (_, _) => await YukleAsync(id);
    }

    private void Hazirla()
    {
        Kurum.ItemsSource = Kurumlar;
        TeslimSekli.ItemsSource = TeslimSekilleri;
        YonuUygula(_yon);
        BaslikYazisi.Text = Title = _yon == "Gelen" ? "Yeni gelen evrak" : "Yeni giden evrak";
        AltBaslik.Text = "Kayıt numarası kaydedince verilir.";
        if (_yon == "Gelen") BelgeTarihi.SelectedDate = DateTime.Today;
        TeslimSekli.Text = "Elden";
        EkSilButonu.Visibility = ApiIstemci.Ornek.Ben?.YoneticiMi == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void YonuUygula(string yon)
    {
        var gelen = yon == "Gelen";
        KurumEtiketi.Text = gelen ? "Gönderen kurum" : "Gönderilen kurum (muhatap)";
        SayiEtiketi.Text = gelen ? "Evrakın sayısı" : "Bizim sayımız (ör. ÇKR-2026/0012)";
        CevapAlani.Visibility = gelen ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task YukleAsync(Guid id)
    {
        try
        {
            _detay = await _api.EvrakAsync(id);
            var x = _detay.Evrak;
            YonuUygula(x.Yon);
            BaslikYazisi.Text = Title = $"{x.KayitNo} · {(x.Yon == "Gelen" ? "Gelen evrak" : "Giden evrak")}";
            AltBaslik.Text = $"Kayıt tarihi {x.KayitTarihi.ToLocalTime():dd.MM.yyyy HH:mm}" + (x.Durum == "Kapandi" && !string.IsNullOrEmpty(x.KapanisNotu) ? $" · Kapanış: {x.KapanisNotu}" : "");
            DurumRozeti.Tag = x.Durum;
            DurumYazisi.Text = Etiket.Durum(x.Durum);
            DurumRozeti.Visibility = Visibility.Visible;

            Kurum.Text = x.Kurum;
            Konu.Text = x.Konu;
            BelgeTarihi.SelectedDate = x.BelgeTarihi?.ToDateTime(TimeOnly.MinValue);
            BelgeSayisi.Text = x.BelgeSayisi ?? "";
            Ozet.Text = x.Ozet ?? "";
            Sec(Ivedilik, x.Ivedilik);
            TeslimSekli.Text = x.TeslimSekli ?? "";
            DosyaKodu.Text = x.DosyaKodu ?? "";
            Gizli.IsChecked = x.Gizli;
            CevapGerekli.IsChecked = x.CevapGerekli;
            SonCevap.SelectedDate = x.SonCevapTarihi?.ToDateTime(TimeOnly.MinValue);
            SonCevapAlani.Visibility = x.CevapGerekli ? Visibility.Visible : Visibility.Collapsed;
            _ilgiliId = x.IlgiliEvrakId;
            IlgiliYazisi.Visibility = Visibility.Collapsed;

            KayitOnce.Visibility = Visibility.Collapsed;
            SagPanel.Visibility = Visibility.Visible;
            HavaleBilgisi.Text = x.HavaleEdilen is null ? "Henüz kimseye havale edilmedi."
                : $"{x.HavaleEdilen} kişisine {x.HavaleTarihi?.ToLocalTime():dd.MM.yyyy HH:mm} tarihinde havale edildi." +
                  (string.IsNullOrWhiteSpace(x.HavaleNotu) ? "" : $"\nNot: {x.HavaleNotu}");
            Ekler.ItemsSource = x.Ekler;

            var baglantilar = new List<EvrakBaglanti>();
            if (_detay.Ilgili is not null) baglantilar.Add(new EvrakBaglanti { Id = _detay.Ilgili.Id, KayitNo = "İlgi: " + _detay.Ilgili.KayitNo, Kurum = _detay.Ilgili.Kurum, Konu = _detay.Ilgili.Konu });
            baglantilar.AddRange(_detay.Cevaplar.Select(c => new EvrakBaglanti { Id = c.Id, KayitNo = "Cevap: " + c.KayitNo, Kurum = c.Kurum, Konu = c.Konu }));
            Baglantilar.ItemsSource = baglantilar;
            BaglantiKutusu.Visibility = baglantilar.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            CevapButonu.Visibility = x.Yon == "Gelen" && x.Durum != "Kapandi" ? Visibility.Visible : Visibility.Collapsed;
            KapatButonu.Visibility = Visibility.Visible;
            KapatButonu.Content = x.Durum == "Kapandi" ? "Yeniden aç" : "Evrakı kapat";
            HavaleButonu.IsEnabled = x.Durum != "Kapandi";

            if (HavaleKisi.ItemsSource is null)
            {
                var kisiler = await _api.HavaleKisileriAsync();
                HavaleKisi.ItemsSource = kisiler;
                HavaleKisi.SelectedItem = kisiler.FirstOrDefault(k => k.Id == x.HavaleEdilenId);
            }
        }
        catch (Exception ex)
        {
            Ui.Hata(ex);
            if (_detay is null) Close();
        }
    }

    private static void Sec(ComboBox c, string deger) =>
        c.SelectedItem = c.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == deger) ?? c.SelectedItem;

    private void CevapGerekli_Click(object sender, RoutedEventArgs e)
    {
        SonCevapAlani.Visibility = CevapGerekli.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        if (CevapGerekli.IsChecked == true && SonCevap.SelectedDate is null) SonCevap.SelectedDate = DateTime.Today.AddDays(7);
    }

    private object Govde()
    {
        var yon = _detay?.Evrak.Yon ?? _yon;
        return new
        {
            yon,
            belgeTarihi = BelgeTarihi.SelectedDate is DateTime bt ? DateOnly.FromDateTime(bt) : (DateOnly?)null,
            belgeSayisi = BelgeSayisi.Text,
            kurum = Kurum.Text,
            konu = Konu.Text,
            ozet = Ozet.Text,
            dosyaKodu = DosyaKodu.Text,
            teslimSekli = TeslimSekli.Text,
            ivedilik = (string)((ComboBoxItem)Ivedilik.SelectedItem).Tag,
            gizli = Gizli.IsChecked == true,
            cevapGerekli = yon == "Gelen" && CevapGerekli.IsChecked == true,
            sonCevapTarihi = SonCevap.SelectedDate is DateTime sc && CevapGerekli.IsChecked == true ? DateOnly.FromDateTime(sc) : (DateOnly?)null,
            ilgiliEvrakId = _ilgiliId,
            resmiYaziId = _detay?.Evrak.ResmiYaziId,
        };
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Kurum.Text) || string.IsNullOrWhiteSpace(Konu.Text))
        {
            Ui.Bilgi("Kurum ve konu zorunludur.");
            return;
        }
        await Ui.Calistir(KaydetButonu, async () =>
        {
            var yeni = _detay is null;
            var k = await _api.EvrakKaydetAsync(_detay?.Evrak.Id, Govde());
            await YukleAsync(k.Id);
            if (yeni)
                Ui.Bilgi($"Evrak {k.KayitNo} numarasıyla kaydedildi.\n\nŞimdi taranmış evrakı ekleyip ilgili kişiye havale edebilirsiniz.");
        });
    }

    private async void Havale_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null) return;
        if (HavaleKisi.SelectedItem is not HavaleKisisi k) { Ui.Bilgi("Havale edilecek kişiyi seçin."); return; }
        await Ui.Calistir(HavaleButonu, async () =>
        {
            await _api.HavaleEtAsync(_detay.Evrak.Id, k.Id, string.IsNullOrWhiteSpace(HavaleNotu.Text) ? null : HavaleNotu.Text.Trim());
            HavaleNotu.Text = "";
            await YukleAsync(_detay.Evrak.Id);
            Ui.Bilgi($"Evrak {k.AdSoyad} kişisine havale edildi. Telefonuna bildirim gidecek.");
        });
    }

    private async void EkEkle_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null) return;
        var d = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Taranmış evrak / ek seçin",
            Filter = "Belge (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png",
            Multiselect = true,
        };
        if (d.ShowDialog() != true) return;
        await Ui.Calistir(EkEkleButonu, async () =>
        {
            foreach (var f in d.FileNames) await _api.EvrakEkYukleAsync(_detay.Evrak.Id, f);
            await YukleAsync(_detay.Evrak.Id);
        });
    }

    private async void EkAc_Click(object sender, RoutedEventArgs e)
    {
        if (Ekler.SelectedItem is not EvrakEkiBilgi ek) { if (e is not MouseButtonEventArgs) Ui.Bilgi("Açmak için bir ek seçin."); return; }
        try { Ui.DosyaAc(await _api.EvrakEkiAsync(ek.Id), $"{_detay!.Evrak.KayitNo.Replace('/', '-')}_{System.IO.Path.GetFileNameWithoutExtension(ek.Ad)}"); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void EkSil_Click(object sender, RoutedEventArgs e)
    {
        if (Ekler.SelectedItem is not EvrakEkiBilgi ek || _detay is null) return;
        if (!Ui.Onay($"\"{ek.Ad}\" eki silinsin mi?")) return;
        await Ui.Calistir(EkSilButonu, async () =>
        {
            await _api.EvrakEkSilAsync(ek.Id);
            await YukleAsync(_detay.Evrak.Id);
        });
    }

    private void Cevap_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null) return;
        var w = new EvrakPenceresi("Giden", _detay.Evrak) { Owner = this };
        w.ShowDialog();
        _ = YukleAsync(_detay.Evrak.Id);
    }

    private async void Kapat_Click(object sender, RoutedEventArgs e)
    {
        if (_detay is null) return;
        var id = _detay.Evrak.Id;
        if (_detay.Evrak.Durum == "Kapandi")
        {
            await Ui.Calistir(KapatButonu, async () => { await _api.EvrakYenidenAcAsync(id); await YukleAsync(id); });
            return;
        }
        var d = new MetinDiyalogu("Evrakı kapat", "Kapanış notu (isteğe bağlı)", "", "ör. Bilgi edinildi, dosyasına kaldırıldı.") { Owner = this };
        if (d.ShowDialog() != true) return;
        await Ui.Calistir(KapatButonu, async () => { await _api.EvrakKapatAsync(id, d.Deger); await YukleAsync(id); });
    }

    private void Baglanti_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Baglantilar.SelectedItem is not EvrakBaglanti b) return;
        new EvrakPenceresi(b.Id) { Owner = this }.ShowDialog();
    }
}
