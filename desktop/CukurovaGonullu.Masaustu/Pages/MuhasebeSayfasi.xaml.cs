using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

/// <summary>Banka ekstresinden okunan bir satır (aktarmadan önce önizleme).</summary>
public class EkstreSatiriVm
{
    public bool Secili { get; set; } = true;
    public DateOnly Tarih { get; set; }
    public string Aciklama { get; set; } = "";
    public decimal Tutar { get; set; }
    public string Anahtar { get; set; } = "";
    public MaliKategoriBilgi? Kalem { get; set; }
    public List<MaliKategoriBilgi> Secenekler { get; set; } = new();
    public string TarihMetni => Tarih.ToString("dd.MM.yyyy");
    public string TutarMetni => (Tutar > 0 ? "+" : "") + Para.Yaz(Tutar);
}

public partial class MuhasebeSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private List<MaliHesapBilgi> _hesaplar = new();
    private List<MaliKategoriBilgi> _kalemler = new();
    private List<MaliKayitBilgi> _kayitlar = new();
    private List<MakbuzBilgi> _makbuzlar = new();
    private AidatListesi? _aidat;
    private MaliRapor? _rapor;
    private List<string[]> _ekstreHam = new();
    private bool _hazir;

    private bool Yonetici => _api.Ben?.YoneticiMi == true;

    public MuhasebeSayfasi()
    {
        InitializeComponent();
        var yil = DateTime.Today.Year;
        var yillar = Enumerable.Range(0, 6).Select(i => (yil - i).ToString()).ToList();
        MYil.ItemsSource = yillar; MYil.SelectedIndex = 0;
        AYil.ItemsSource = yillar; AYil.SelectedIndex = 0;
        KBas.SelectedDate = new DateTime(yil, DateTime.Today.Month, 1);
        KBit.SelectedDate = DateTime.Today;
        DonemAyarla();
        OnaylaButonu.Visibility = Yonetici ? Visibility.Visible : Visibility.Collapsed;
        HesapEkleButonu.IsEnabled = HesapDuzenleButonu.IsEnabled = Yonetici;
        ATutarButonu.IsEnabled = ATutar.IsEnabled = Yonetici;
        _hazir = true;
    }

    // ------------------------------------------------------------------ genel
    public async Task YenileAsync()
    {
        _hesaplar = await _api.MaliHesaplarAsync();
        _kalemler = await _api.MaliKategorilerAsync();
        var seciliHesap = (KHesap.SelectedItem as MaliHesapBilgi)?.Id;
        var hepsi = new List<MaliHesapBilgi> { new() { Id = Guid.Empty, Ad = "Tüm hesaplar", Tur = "" } };
        KHesap.ItemsSource = hepsi.Concat(_hesaplar).ToList();
        KHesap.SelectedItem = ((List<MaliHesapBilgi>)KHesap.ItemsSource).FirstOrDefault(h => h.Id == (seciliHesap ?? Guid.Empty));
        EHesap.ItemsSource = _hesaplar.Where(h => h.Aktif).ToList();
        if (EHesap.SelectedItem is null) EHesap.SelectedItem = _hesaplar.FirstOrDefault(h => h.Tur == "Banka" && h.Aktif);
        await AktifSekmeyiYenileAsync();
    }

    private async Task AktifSekmeyiYenileAsync()
    {
        if (SOzet.IsChecked == true) await OzetAsync();
        else if (SGrafik.IsChecked == true) await GrafikAsync();
        else if (SKayit.IsChecked == true) await KayitlarAsync();
        else if (SMakbuz.IsChecked == true) await MakbuzlarAsync();
        else if (SAidat.IsChecked == true) await AidatlarAsync();
        else if (SHesap.IsChecked == true) { HTablo.ItemsSource = _hesaplar; KalemTablo.ItemsSource = _kalemler; }
        else if (SRapor.IsChecked == true && _rapor is null) await RaporAsync();
    }

    private async void Sekme_Checked(object sender, RoutedEventArgs e)
    {
        if (!_hazir) return;
        POzet.Visibility = Gor(SOzet); PGrafik.Visibility = Gor(SGrafik); PKayit.Visibility = Gor(SKayit); PMakbuz.Visibility = Gor(SMakbuz);
        PAidat.Visibility = Gor(SAidat); PEkstre.Visibility = Gor(SEkstre); PRapor.Visibility = Gor(SRapor); PHesap.Visibility = Gor(SHesap);
        try { await AktifSekmeyiYenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private static Visibility Gor(RadioButton r) => r.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

    private async Task Calistir(Func<Task> is_)
    {
        try { await is_(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private bool PencereAc(Window w)
    {
        w.Owner = Window.GetWindow(this);
        return w.ShowDialog() == true;
    }

    // ------------------------------------------------------------------ özet
    private async Task OzetAsync()
    {
        var o = await _api.MuhasebeOzetAsync();
        _hesaplar = o.Hesaplar;
        OToplam.Text = Para.Yaz(o.ToplamBakiye);
        OGelir.Text = Para.Yaz(o.BuAyGelir);
        OGider.Text = Para.Yaz(o.BuAyGider);
        OOnay.Text = o.OnayBekleyen.ToString();
        OHesaplar.ItemsSource = o.Hesaplar.Where(h => h.Aktif).ToList();
        var uyari = new List<string>();
        if (o.OnayBekleyen > 0) uyari.Add($"{o.OnayBekleyen} kayıt başkan onayı bekliyor");
        if (o.KategorisizKayit > 0) uyari.Add($"{o.KategorisizKayit} kaydın kalemi seçilmemiş (raporda 'sınıflandırılmamış' görünür)");
        OUyariYazi.Text = string.Join("  ·  ", uyari);
        OUyari.Visibility = uyari.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ------------------------------------------------------------------ grafikler
    private async Task GrafikAsync()
    {
        var periyot = GHafta.IsChecked == true ? "hafta" : GYil.IsChecked == true ? "yil" : "ay";
        var seri = await _api.MaliSeriAsync(periyot);
        Grafik.Ayarla(seri.Select(x => x.Etiket).ToList(), new()
        {
            new("Gelir", Controls.CubukGrafik.Gelir, seri.Select(x => (double)x.Gelir).ToList()),
            new("Gider", Controls.CubukGrafik.Gider, seri.Select(x => (double)x.Gider).ToList()),
        }, Controls.CubukGrafik.KisaPara);
        GTablo.ItemsSource = seri.AsEnumerable().Reverse().ToList();
        var g = seri.Sum(x => x.Gelir); var d = seri.Sum(x => x.Gider);
        var ad = periyot == "hafta" ? "Son 12 hafta" : periyot == "yil" ? "Son 5 yıl" : "Son 12 ay";
        GOzet.Text = $"{ad}: gelir {Para.Yaz(g)} · gider {Para.Yaz(d)} · fark {Para.Yaz(g - d)}   (çubukların üzerine gelince ayrıntı görünür)";
    }

    private async void Periyot_Checked(object sender, RoutedEventArgs e)
    {
        if (_hazir && SGrafik.IsChecked == true) await Calistir(GrafikAsync);
    }

    // ------------------------------------------------------------------ kayıtlar
    private async Task KayitlarAsync()
    {
        var hesap = KHesap.SelectedItem is MaliHesapBilgi h && h.Id != Guid.Empty ? h.Id : (Guid?)null;
        var tur = (KTur.SelectedItem as ComboBoxItem)?.Tag as string;
        _kayitlar = await _api.MaliKayitlarAsync(
            KBas.SelectedDate is DateTime b ? DateOnly.FromDateTime(b) : null,
            KBit.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null,
            hesap, tur, KAra.Text, KOnaysiz.IsChecked == true, KIptal.IsChecked == true);
        KTablo.ItemsSource = _kayitlar;
        var gecerli = _kayitlar.Where(k => !k.Iptal).ToList();
        decimal giris, cikis;
        if (hesap is { } hid)
        {
            giris = gecerli.Where(k => (k.Tur == "Gelir" && k.HesapId == hid) || (k.Tur == "Virman" && k.KarsiHesapId == hid)).Sum(k => k.Tutar);
            cikis = gecerli.Where(k => (k.Tur == "Gider" || k.Tur == "Virman") && k.HesapId == hid).Sum(k => k.Tutar);
        }
        else
        {
            giris = gecerli.Where(k => k.Tur == "Gelir").Sum(k => k.Tutar);
            cikis = gecerli.Where(k => k.Tur == "Gider").Sum(k => k.Tutar);
        }
        KToplam.Text = $"{gecerli.Count} kayıt · Giriş {Para.Yaz(giris)} · Çıkış {Para.Yaz(cikis)} · Fark {Para.Yaz(giris - cikis)}";
    }

    private async void KayitListele_Click(object sender, RoutedEventArgs e) => await Calistir(KayitlarAsync);

    private async Task YeniKayitAsync(string tur)
    {
        if (_hesaplar.Count == 0) _hesaplar = await _api.MaliHesaplarAsync();
        if (_kalemler.Count == 0) _kalemler = await _api.MaliKategorilerAsync();
        if (PencereAc(new MaliKayitPenceresi(tur, _hesaplar, _kalemler))) await AktifSekmeyiYenileAsync();
    }

    private async void YeniGelir_Click(object sender, RoutedEventArgs e) => await Calistir(() => YeniKayitAsync("Gelir"));
    private async void YeniGider_Click(object sender, RoutedEventArgs e) => await Calistir(() => YeniKayitAsync("Gider"));
    private async void YeniVirman_Click(object sender, RoutedEventArgs e) => await Calistir(() => YeniKayitAsync("Virman"));

    private MaliKayitBilgi? SeciliKayit()
    {
        if (KTablo.SelectedItem is MaliKayitBilgi k) return k;
        Ui.Bilgi("Önce listeden bir kayıt seçin.");
        return null;
    }

    private async void KayitDuzenle_Click(object sender, RoutedEventArgs e)
    {
        if (SeciliKayit() is not { } k) return;
        if (k.Iptal) { Ui.Bilgi($"Bu kayıt iptal edilmiş: {k.IptalNedeni}"); return; }
        if (k.Otomatik) { Ui.Bilgi("Bu kayıt bağış makbuzundan veya aidat tahsilatından geldi. Değiştirmek için ilgili makbuzu/aidatı iptal edip yeniden girin."); return; }
        if (k.Onayli && !Yonetici) { Ui.Bilgi("Onaylanmış kaydı yalnızca başkan veya yönetici değiştirebilir."); return; }
        await Calistir(async () =>
        {
            if (PencereAc(new MaliKayitPenceresi(k.Tur, _hesaplar, _kalemler, k))) await KayitlarAsync();
        });
    }

    private async void Onayla_Click(object sender, RoutedEventArgs e)
    {
        var secili = KTablo.SelectedItems.OfType<MaliKayitBilgi>().Where(k => !k.Onayli && !k.Iptal).ToList();
        if (secili.Count == 0) { Ui.Bilgi("Onaylanacak kayıtları seçin (Ctrl veya Shift ile birden fazla). İpucu: 'Onay bekleyenler' kutusunu işaretleyip Ctrl+A yapabilirsiniz."); return; }
        if (!Ui.Onay($"{secili.Count} kayıt, toplam {Para.Yaz(secili.Sum(k => k.Tutar))} onaylansın mı?")) return;
        await Calistir(async () => { await _api.MaliKayitOnaylaAsync(secili.Select(k => k.Id)); await KayitlarAsync(); });
    }

    private async void KayitIptal_Click(object sender, RoutedEventArgs e)
    {
        if (SeciliKayit() is not { } k || k.Iptal) return;
        if (k.Otomatik) { Ui.Bilgi("Bu kayıt makbuz veya aidattan geliyor; ilgili sekmeden iptal edin."); return; }
        var d = new MetinDiyalogu("Kaydı iptal et", "İptal nedeni", null, $"{k.TarihMetni} · {k.Aciklama} · {Para.Yaz(k.Tutar)}\nKayıt silinmez; iptal olarak işaretlenir ve raporlara girmez.", zorunlu: true);
        if (!PencereAc(d)) return;
        await Calistir(async () => { await _api.MaliKayitIptalAsync(k.Id, d.Deger); await KayitlarAsync(); });
    }

    private async void BelgeEkle_Click(object sender, RoutedEventArgs e)
    {
        if (SeciliKayit() is not { } k) return;
        var dosya = Ui.TaramaSec();
        if (dosya is null) return;
        await Calistir(async () => { await _api.MaliBelgeYukleAsync(k.Id, dosya); await KayitlarAsync(); });
    }

    private async void BelgeAc_Click(object sender, RoutedEventArgs e)
    {
        if (SeciliKayit() is not { } k) return;
        if (!k.BelgeVar) { Ui.Bilgi("Bu kayda belge eklenmemiş."); return; }
        await Calistir(async () => Ui.DosyaAc(await _api.MaliBelgeAsync(k.Id), $"belge_{k.TarihMetni}"));
    }

    private void Defter_Click(object sender, RoutedEventArgs e)
    {
        var liste = _kayitlar.Where(k => !k.Iptal).OrderBy(k => k.Tarih).ToList();
        if (liste.Count == 0) { Ui.Bilgi("Yazdırılacak kayıt yok."); return; }
        var hesap = KHesap.SelectedItem as MaliHesapBilgi;
        var tekHesap = hesap is { Id: var hid } && hid != Guid.Empty;
        var donem = $"{KBas.SelectedDate:dd.MM.yyyy} – {KBit.SelectedDate:dd.MM.yyyy}";
        var sutunlar = new List<TabloCiktisi.Sutun>
        {
            new("Tarih", 70), new("Hesap", 1), new("Kalem", 1), new("Açıklama", 1.8), new("Karşı taraf", 1), new("Belge", 80),
            new("Giriş", 95, true), new("Çıkış", 95, true),
        };
        decimal giris = 0, cikis = 0;
        var satirlar = new List<string[]>();
        foreach (var k in liste)
        {
            decimal g = 0, c = 0;
            if (tekHesap)
            {
                if (k.Tur == "Gelir" || (k.Tur == "Virman" && k.KarsiHesapId == hesap!.Id)) g = k.Tutar; else c = k.Tutar;
            }
            else if (k.Tur == "Gelir") g = k.Tutar;
            else if (k.Tur == "Gider") c = k.Tutar;
            giris += g; cikis += c;
            satirlar.Add(new[] { k.TarihMetni, k.HesapMetni, k.KalemMetni, k.Aciklama, k.KarsiTaraf ?? "", k.BelgeNo ?? "",
                g > 0 ? Para.Yaz(g) : "", c > 0 ? Para.Yaz(c) : (k.Tur == "Virman" && !tekHesap ? "↔ " + Para.Yaz(k.Tutar) : "") });
        }
        var baslik = tekHesap ? $"{hesap!.Ad.ToUpper(Etiket.Tr)} DEFTERİ" : "KASA · BANKA HAREKETLERİ";
        TabloCiktisi.Yazdir(baslik, donem,
            new() { new("", sutunlar, satirlar, new[] { "", "", "", "TOPLAM", "", "", Para.Yaz(giris), Para.Yaz(cikis) }) },
            yatay: true, imzalar: new[] { "Sayman", "Şube Başkanı", "Denetim Kurulu" },
            not: liste.Any(k => !k.Onayli) ? $"Not: Listede {liste.Count(k => !k.Onayli)} kayıt henüz başkan onayı almamıştır." : null);
    }

    // ------------------------------------------------------------------ makbuzlar
    private int SeciliYil(ComboBox c) => int.TryParse(c.SelectedItem as string, out var y) ? y : DateTime.Today.Year;

    private async Task MakbuzlarAsync()
    {
        _makbuzlar = await _api.MakbuzlarAsync(SeciliYil(MYil));
        MTablo.ItemsSource = _makbuzlar;
        var gecerli = _makbuzlar.Where(m => !m.Iptal).ToList();
        MToplam.Text = $"{gecerli.Count} makbuz · toplam {Para.Yaz(gecerli.Sum(m => m.Tutar))}" +
                       (_makbuzlar.Count > gecerli.Count ? $" · {_makbuzlar.Count - gecerli.Count} iptal" : "");
    }

    private async void MakbuzYil_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hazir && SMakbuz.IsChecked == true) await Calistir(MakbuzlarAsync);
    }

    private async void YeniMakbuz_Click(object sender, RoutedEventArgs e)
    {
        await Calistir(async () =>
        {
            if (_hesaplar.Count == 0) _hesaplar = await _api.MaliHesaplarAsync();
            var w = new MakbuzPenceresi(_hesaplar);
            if (PencereAc(w)) { Ui.Bilgi($"{w.Kesilen?.MakbuzNo} numaralı makbuz kesildi; kasa/banka kaydı ve bağışçı kaydı oluşturuldu."); await AktifSekmeyiYenileAsync(); }
        });
    }

    private void MakbuzYazdir_Click(object sender, RoutedEventArgs e)
    {
        if (MTablo.SelectedItem is not MakbuzBilgi m) { Ui.Bilgi("Yazdırılacak makbuzu seçin."); return; }
        MakbuzCiktisi.Yazdir(m);
    }

    private async void MakbuzIptal_Click(object sender, RoutedEventArgs e)
    {
        if (MTablo.SelectedItem is not MakbuzBilgi m || m.Iptal) return;
        var d = new MetinDiyalogu("Makbuzu iptal et", "İptal nedeni", null,
            $"{m.MakbuzNo} · {m.BagisciAdi} · {m.TutarMetni}\nMakbuz numarası boşa düşmez, 'iptal' olarak kalır; kasa kaydı da iptal edilir.", zorunlu: true);
        if (!PencereAc(d)) return;
        await Calistir(async () => { await _api.MakbuzIptalAsync(m.Id, d.Deger); await MakbuzlarAsync(); });
    }

    private void MakbuzListe_Click(object sender, RoutedEventArgs e)
    {
        if (_makbuzlar.Count == 0) { Ui.Bilgi("Bu yıl için makbuz yok."); return; }
        var sutunlar = new List<TabloCiktisi.Sutun> { new("Makbuz no", 95), new("Tarih", 75), new("Bağışçı", 1.5), new("Amaç", 1.5), new("Ödeme", 90), new("Tutar", 100, true), new("Durum", 70) };
        var satirlar = _makbuzlar.OrderBy(m => m.MakbuzNo).Select(m => new[] { m.MakbuzNo, m.TarihMetni, m.BagisciAdi, m.Aciklama ?? "", m.OdemeMetni, m.TutarMetni, m.DurumMetni }).ToList();
        var toplam = _makbuzlar.Where(m => !m.Iptal).Sum(m => m.Tutar);
        TabloCiktisi.Yazdir("BAĞIŞ MAKBUZU LİSTESİ", $"{SeciliYil(MYil)} yılı",
            new() { new("", sutunlar, satirlar, new[] { "", "", "TOPLAM (iptaller hariç)", "", "", Para.Yaz(toplam), "" }) },
            yatay: false, imzalar: new[] { "Sayman", "Şube Başkanı" });
    }

    // ------------------------------------------------------------------ aidatlar
    private async Task AidatlarAsync()
    {
        _aidat = await _api.AidatlarAsync(SeciliYil(AYil));
        ATutar.Text = _aidat.Tutar > 0 ? _aidat.Tutar.ToString("#,##0.00", Etiket.Tr) : "";
        ATablo.ItemsSource = _aidat.Uyeler;
        var odeyen = _aidat.Uyeler.Count(u => u.Odenen > 0 && u.Kalan <= 0);
        AOzet.Text = $"{_aidat.Uyeler.Count} üye · {odeyen} tam ödedi · tahsil edilen {Para.Yaz(_aidat.ToplamTahsil)}" +
                     (_aidat.Beklenen > 0 ? $" / beklenen {Para.Yaz(_aidat.Beklenen)}" : " · yıllık aidat tutarı girilmemiş");
    }

    private async void AidatYil_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hazir && SAidat.IsChecked == true) await Calistir(AidatlarAsync);
    }

    private async void AidatTutar_Click(object sender, RoutedEventArgs e)
    {
        if (!Para.Coz(ATutar.Text, out var t) || t < 0) { Ui.Bilgi("Geçerli bir tutar yazın."); return; }
        await Calistir(async () => { await _api.AidatTutariAsync(SeciliYil(AYil), t); await AidatlarAsync(); });
    }

    private async void AidatTahsil_Click(object sender, RoutedEventArgs e)
    {
        if (ATablo.SelectedItem is not AidatUye u) { Ui.Bilgi("Üye seçin. Üye listesi 'Üyeler ve Kurullar' sayfasından gelir."); return; }
        await Calistir(async () =>
        {
            if (_hesaplar.Count == 0) _hesaplar = await _api.MaliHesaplarAsync();
            var onerilen = u.Kalan > 0 ? u.Kalan : _aidat?.Tutar ?? 0;
            if (PencereAc(new AidatPenceresi(u, SeciliYil(AYil), onerilen, _hesaplar))) await AidatlarAsync();
        });
    }

    private async void AidatIptal_Click(object sender, RoutedEventArgs e)
    {
        if (ATablo.SelectedItem is not AidatUye u || u.Odemeler.Count == 0) { Ui.Bilgi("Ödemesi olan bir üye seçin."); return; }
        var son = u.Odemeler.OrderBy(o => o.OdemeTarihi).Last();
        if (!Ui.Onay($"{u.AdSoyad} — {son.OdemeTarihi:dd.MM.yyyy} tarihli {Para.Yaz(son.Tutar)} ödeme iptal edilsin mi?")) return;
        await Calistir(async () => { await _api.AidatIptalAsync(son.Id); await AidatlarAsync(); });
    }

    private void AidatListe_Click(object sender, RoutedEventArgs e)
    {
        if (_aidat is null || _aidat.Uyeler.Count == 0) { Ui.Bilgi("Liste boş."); return; }
        var sutunlar = new List<TabloCiktisi.Sutun> { new("Üye", 1.6), new("Üye no", 80), new("Ödenen", 100, true), new("Kalan", 100, true), new("Son ödeme", 85), new("Durum", 75) };
        var satirlar = _aidat.Uyeler.Select(u => new[] { u.AdSoyad, u.UyeNo ?? "", u.OdenenMetni, u.KalanMetni, u.SonOdemeMetni, u.DurumMetni }).ToList();
        TabloCiktisi.Yazdir("ÜYE AİDAT DURUMU", $"{_aidat.Yil} yılı · yıllık aidat {Para.Yaz(_aidat.Tutar)}",
            new() { new("", sutunlar, satirlar, new[] { "TOPLAM", "", Para.Yaz(_aidat.ToplamTahsil), Para.Yaz(_aidat.Uyeler.Sum(u => u.Kalan)), "", "" }) },
            yatay: false, imzalar: new[] { "Sayman", "Şube Başkanı" });
    }

    // ------------------------------------------------------------------ hesaplar · kalemler
    private async void HesapEkle_Click(object sender, RoutedEventArgs e)
    {
        if (PencereAc(new HesapPenceresi(null))) await Calistir(YenileAsync);
    }

    private async void HesapDuzenle_Click(object sender, RoutedEventArgs e)
    {
        if (!Yonetici) { Ui.Bilgi("Hesapları yalnızca başkan veya yönetici değiştirebilir."); return; }
        if (HTablo.SelectedItem is not MaliHesapBilgi h) { Ui.Bilgi("Hesap seçin."); return; }
        if (PencereAc(new HesapPenceresi(h))) await Calistir(YenileAsync);
    }

    private async Task KalemEkleAsync(string tur)
    {
        var d = new MetinDiyalogu(tur == "Gelir" ? "Yeni gelir kalemi" : "Yeni gider kalemi", "Kalem adı", null,
            tur == "Gelir" ? "ör. Kermes geliri" : "ör. Araç sigortası", zorunlu: true);
        if (!PencereAc(d)) return;
        await _api.MaliKategoriKaydetAsync(null, new { ad = d.Deger, tur, aktif = true });
        await YenileAsync();
    }

    private async void GelirKalemi_Click(object sender, RoutedEventArgs e) => await Calistir(() => KalemEkleAsync("Gelir"));
    private async void GiderKalemi_Click(object sender, RoutedEventArgs e) => await Calistir(() => KalemEkleAsync("Gider"));

    private async void KalemAd_Click(object sender, RoutedEventArgs e)
    {
        if (KalemTablo.SelectedItem is not MaliKategoriBilgi k) { Ui.Bilgi("Kalem seçin."); return; }
        var d = new MetinDiyalogu("Kalem adını değiştir", "Kalem adı", k.Ad, zorunlu: true);
        if (!PencereAc(d)) return;
        await Calistir(async () => { await _api.MaliKategoriKaydetAsync(k.Id, new { ad = d.Deger, tur = k.Tur, aktif = k.Aktif }); await YenileAsync(); });
    }

    private async void KalemAktif_Click(object sender, RoutedEventArgs e)
    {
        if (KalemTablo.SelectedItem is not MaliKategoriBilgi k) { Ui.Bilgi("Kalem seçin."); return; }
        await Calistir(async () => { await _api.MaliKategoriKaydetAsync(k.Id, new { ad = k.Ad, tur = k.Tur, aktif = !k.Aktif }); await YenileAsync(); });
    }

    // ------------------------------------------------------------------ banka ekstresi
    private static readonly (string[] Kelimeler, string Kalem)[] Tahminler =
    {
        (new[] { "aidat" }, MuhasebeKalem.Aidat),
        (new[] { "bağış", "bagis", "bağis", "bagış", "kurban", "fitre", "zekat", "zekât" }, MuhasebeKalem.Bagis),
        (new[] { "faiz" }, "Faiz / banka geliri"),
        (new[] { "kira" }, "Kira"),
        (new[] { "enerjisa", "toroslar", "elektrik", "aski", "su idaresi", "doğalgaz", "dogalgaz", "aksagaz", "igdaş" }, "Elektrik · su · doğalgaz"),
        (new[] { "turkcell", "vodafone", "türk telekom", "turk telekom", "superonline", "internet" }, "İnternet · telefon"),
        (new[] { "akaryakıt", "akaryakit", "opet", "shell", "petrol ofisi", "bp ", "total" }, "Yakıt · ulaşım"),
        (new[] { "masraf", "komisyon", "ücret", "ucret", "eft ücr", "havale ücr", "bsmv" }, "Banka masrafı"),
        (new[] { "maaş", "maas", "sgk", "personel" }, "Personel"),
        (new[] { "vergi", "harç", "harc", "gib " }, "Vergi · harç"),
        (new[] { "genel müdürlük", "genel mudurluk", "kızılay genel", "kizilay genel" }, "Genel Merkez aktarımı"),
    };

    private static class MuhasebeKalem
    {
        public const string Bagis = "Bağış (nakdi)";
        public const string Aidat = "Üye aidatı";
    }

    private void EkstreSec_Click(object sender, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Banka ekstresi (CSV)", Filter = "CSV dosyası (*.csv;*.txt)|*.csv;*.txt" };
        if (d.ShowDialog() != true) return;
        try
        {
            _ekstreHam = CsvOku(d.FileName);
            if (_ekstreHam.Count < 2) { Ui.Bilgi("Dosyada satır bulunamadı."); return; }
            // Başlık satırı: ilk 15 satırda "tarih" geçen satır (bankalar üste hesap bilgisi yazabiliyor)
            var basIndeks = _ekstreHam.Take(15).ToList().FindIndex(r => r.Any(h => h.ToLower(Etiket.Tr).Contains("tarih")));
            if (basIndeks > 0) _ekstreHam = _ekstreHam.Skip(basIndeks).ToList();
            var basliklar = new[] { "—" }.Concat(_ekstreHam[0].Select((h, i) => $"{i + 1}: {h}")).ToList();
            _hazir = false;
            foreach (var c in new[] { ETarihS, EAciklamaS, ETutarS, EBorcS, EAlacakS }) c.ItemsSource = basliklar;
            int Bul(params string[] k) => _ekstreHam[0].ToList().FindIndex(h => k.Any(x => h.ToLower(Etiket.Tr).Contains(x))) + 1;
            ETarihS.SelectedIndex = Math.Max(0, Bul("tarih"));
            EAciklamaS.SelectedIndex = Math.Max(0, Bul("açıklama", "aciklama", "işlem", "islem", "detay"));
            var tutar = Bul("tutar", "miktar");
            ETutarS.SelectedIndex = Math.Max(0, tutar);
            EBorcS.SelectedIndex = tutar > 0 ? 0 : Math.Max(0, Bul("borç", "borc", "çıkan"));
            EAlacakS.SelectedIndex = tutar > 0 ? 0 : Math.Max(0, Bul("alacak", "giren"));
            _hazir = true;
            EkstreHazirla();
        }
        catch (Exception ex) { _hazir = true; Ui.Hata(new ApiHatasi("Dosya okunamadı: " + ex.Message)); }
    }

    private void EkstreEsle_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hazir && _ekstreHam.Count > 0) EkstreHazirla();
    }

    private void EkstreHazirla()
    {
        int t = ETarihS.SelectedIndex - 1, a = EAciklamaS.SelectedIndex - 1, tu = ETutarS.SelectedIndex - 1, b = EBorcS.SelectedIndex - 1, al = EAlacakS.SelectedIndex - 1;
        if (t < 0 || a < 0 || (tu < 0 && b < 0 && al < 0)) { ETablo.ItemsSource = null; EOzet.Text = "Tarih, açıklama ve tutar sütunlarını eşleştirin."; return; }
        var hesapId = (EHesap.SelectedItem as MaliHesapBilgi)?.Id ?? Guid.Empty;
        var satirlar = new List<EkstreSatiriVm>();
        var tekrar = new Dictionary<string, int>();
        foreach (var r in _ekstreHam.Skip(1))
        {
            string H(int i) => i >= 0 && i < r.Length ? r[i] : "";
            if (!TarihCoz(H(t), out var tarih)) continue;
            decimal tutar;
            if (tu >= 0) { if (!Para.Coz(H(tu), out tutar)) continue; }
            else
            {
                Para.Coz(H(al), out var giren);
                Para.Coz(H(b), out var cikan);
                tutar = Math.Abs(giren) - Math.Abs(cikan);
            }
            if (tutar == 0) continue;
            var aciklama = H(a).Trim();
            var temel = $"{hesapId}|{tarih:yyyy-MM-dd}|{tutar.ToString(CultureInfo.InvariantCulture)}|{aciklama.ToLowerInvariant()}";
            tekrar[temel] = tekrar.GetValueOrDefault(temel) + 1;
            var anahtar = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{temel}|{tekrar[temel]}")))[..40];
            var tur = tutar > 0 ? "Gelir" : "Gider";
            var secenekler = _kalemler.Where(k => k.Tur == tur && k.Aktif).ToList();
            var kucuk = aciklama.ToLower(Etiket.Tr);
            var tahmin = Tahminler.FirstOrDefault(x => x.Kelimeler.Any(kucuk.Contains)).Kalem;
            satirlar.Add(new EkstreSatiriVm
            {
                Tarih = tarih, Aciklama = aciklama, Tutar = tutar, Anahtar = anahtar, Secenekler = secenekler,
                Kalem = secenekler.FirstOrDefault(k => k.Ad == tahmin)
                        ?? secenekler.FirstOrDefault(k => k.Ad == (tur == "Gelir" ? "Diğer gelir" : "Diğer gider")),
            });
        }
        ETablo.ItemsSource = satirlar;
        EOzet.Text = $"{satirlar.Count} hareket okundu · giren {Para.Yaz(satirlar.Where(s => s.Tutar > 0).Sum(s => s.Tutar))} · çıkan {Para.Yaz(-satirlar.Where(s => s.Tutar < 0).Sum(s => s.Tutar))}";
    }

    private static bool TarihCoz(string s, out DateOnly tarih)
    {
        s = s.Trim();
        if (s.Length > 10 && s[10] == ' ') s = s[..10];
        string[] bicimler = { "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yy" };
        if (DateTime.TryParseExact(s, bicimler, Etiket.Tr, DateTimeStyles.None, out var t)) { tarih = DateOnly.FromDateTime(t); return true; }
        tarih = default;
        return false;
    }

    /// <summary>Ayırıcıyı (; , sekme) ve kodlamayı (UTF-8 / Windows-1254) kendisi bulur; tırnaklı alanları destekler.</summary>
    private static List<string[]> CsvOku(string yol)
    {
        var bayt = File.ReadAllBytes(yol);
        string metin;
        try { metin = new UTF8Encoding(false, true).GetString(bayt); }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            metin = Encoding.GetEncoding(1254).GetString(bayt);
        }
        metin = metin.TrimStart('﻿');
        var ilkSatirlar = metin.Split('\n').Take(20).ToList();
        var ayirici = new[] { ';', '\t', ',' }.OrderByDescending(c => ilkSatirlar.Sum(l => l.Count(x => x == c))).First();

        var sonuc = new List<string[]>();
        var alan = new StringBuilder();
        var satir = new List<string>();
        var tirnak = false;
        for (var i = 0; i < metin.Length; i++)
        {
            var c = metin[i];
            if (tirnak)
            {
                if (c == '"' && i + 1 < metin.Length && metin[i + 1] == '"') { alan.Append('"'); i++; }
                else if (c == '"') tirnak = false;
                else alan.Append(c);
            }
            else if (c == '"') tirnak = true;
            else if (c == ayirici) { satir.Add(alan.ToString().Trim()); alan.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < metin.Length && metin[i + 1] == '\n') i++;
                satir.Add(alan.ToString().Trim()); alan.Clear();
                if (satir.Any(x => x.Length > 0)) sonuc.Add(satir.ToArray());
                satir = new List<string>();
            }
            else alan.Append(c);
        }
        satir.Add(alan.ToString().Trim());
        if (satir.Any(x => x.Length > 0)) sonuc.Add(satir.ToArray());
        return sonuc;
    }

    private async void EkstreAktar_Click(object sender, RoutedEventArgs e)
    {
        if (EHesap.SelectedItem is not MaliHesapBilgi h) { Ui.Bilgi("Hareketlerin işleneceği banka hesabını seçin."); return; }
        if (ETablo.ItemsSource is not List<EkstreSatiriVm> satirlar) { Ui.Bilgi("Önce CSV dosyasını seçin."); return; }
        ETablo.CommitEdit(DataGridEditingUnit.Row, true);
        var secili = satirlar.Where(s => s.Secili).ToList();
        if (secili.Count == 0) { Ui.Bilgi("Aktarılacak satır seçilmedi."); return; }
        if (!Ui.Onay($"{secili.Count} hareket '{h.Ad}' hesabına aktarılsın mı?\nDaha önce aktarılmış satırlar otomatik atlanır.")) return;
        await Ui.Calistir(EAktarButonu, async () =>
        {
            var c = await _api.EkstreAktarAsync(new
            {
                hesapId = h.Id,
                satirlar = secili.Select(s => new { tarih = s.Tarih, aciklama = s.Aciklama, tutar = s.Tutar, kategoriId = s.Kalem?.Id, anahtar = s.Anahtar, karsiTaraf = (string?)null }),
            });
            var eklenen = c.GetProperty("eklenen").GetInt32();
            var atlanan = c.GetProperty("atlanan").GetInt32();
            Ui.Bilgi($"{eklenen} hareket aktarıldı" + (atlanan > 0 ? $", {atlanan} satır daha önce aktarıldığı için atlandı." : ".") +
                     "\n\nAktarılan kayıtlar başkan onayı bekliyor.");
            ETablo.ItemsSource = null;
            _ekstreHam.Clear();
            EOzet.Text = "";
        });
    }

    // ------------------------------------------------------------------ raporlar
    private void DonemAyarla()
    {
        var bugun = DateTime.Today;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        (DateTime bas, DateTime bit)? d = RDonem.SelectedIndex switch
        {
            0 => (ayBasi, bugun),
            1 => (ayBasi.AddMonths(-1), ayBasi.AddDays(-1)),
            2 => (new DateTime(bugun.Year, 1, 1), bugun),
            3 => (new DateTime(bugun.Year - 1, 1, 1), new DateTime(bugun.Year - 1, 12, 31)),
            _ => null,
        };
        if (d is { } x) { RBas.SelectedDate = x.bas; RBit.SelectedDate = x.bit; }
        RBas.IsEnabled = RBit.IsEnabled = d is null;
    }

    private void RaporDonem_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (RBas is null) return;
        DonemAyarla();
    }

    private async Task RaporAsync()
    {
        if (RBas.SelectedDate is not DateTime b || RBit.SelectedDate is not DateTime t) { Ui.Bilgi("Tarih aralığını seçin."); return; }
        _rapor = await _api.MaliRaporAsync(DateOnly.FromDateTime(b), DateOnly.FromDateTime(t));
        RGelir.Text = Para.Yaz(_rapor.ToplamGelir);
        RGider.Text = Para.Yaz(_rapor.ToplamGider);
        RFark.Text = Para.Yaz(_rapor.ToplamGelir - _rapor.ToplamGider);
        RGelirler.ItemsSource = _rapor.Gelirler;
        RGiderler.ItemsSource = _rapor.Giderler;
        RHesaplar.ItemsSource = _rapor.Hesaplar;
        RAylik.ItemsSource = _rapor.Aylik;
        RUyari.Text = _rapor.OnaysizKayit > 0 ? $"⚠ Bu dönemde {_rapor.OnaysizKayit} kayıt henüz onaylanmadı; rapor kesinleşmeden önce onaylanmalı." : "";
        RUyari.Visibility = _rapor.OnaysizKayit > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void RaporGetir_Click(object sender, RoutedEventArgs e) => await Calistir(RaporAsync);

    private void RaporYazdir_Click(object sender, RoutedEventArgs e)
    {
        if (_rapor is not { } r) { Ui.Bilgi("Önce raporu getirin."); return; }
        var donem = $"{r.Baslangic:dd.MM.yyyy} – {r.Bitis:dd.MM.yyyy}";
        var kalemSutun = new List<TabloCiktisi.Sutun> { new("Kalem", 1), new("İşlem", 60, true), new("Tutar", 120, true) };
        var bolumler = new List<TabloCiktisi.Bolum>
        {
            new("Özet", new() { new("", 1), new("Tutar", 140, true) }, new()
            {
                new[] { "Toplam gelir", Para.Yaz(r.ToplamGelir) },
                new[] { "Toplam gider", Para.Yaz(r.ToplamGider) },
            }, new[] { "Gelir − gider farkı", Para.Yaz(r.ToplamGelir - r.ToplamGider) }),
            new("Gelirler", kalemSutun, r.Gelirler.Select(k => new[] { k.Kalem, k.Adet.ToString(), k.TutarMetni }).ToList(),
                new[] { "Toplam", r.Gelirler.Sum(k => k.Adet).ToString(), Para.Yaz(r.ToplamGelir) }),
            new("Giderler", kalemSutun, r.Giderler.Select(k => new[] { k.Kalem, k.Adet.ToString(), k.TutarMetni }).ToList(),
                new[] { "Toplam", r.Giderler.Sum(k => k.Adet).ToString(), Para.Yaz(r.ToplamGider) }),
            new("Kasa ve banka bakiyeleri", new() { new("Hesap", 1), new("Dönem başı", 120, true), new("Dönem sonu", 120, true) },
                r.Hesaplar.Select(h => new[] { h.Ad, h.AcilisMetni, h.KapanisMetni }).ToList(),
                new[] { "Toplam", Para.Yaz(r.Hesaplar.Sum(h => h.Acilis)), Para.Yaz(r.Hesaplar.Sum(h => h.Kapanis)) }),
        };
        if (r.Aylik.Count > 1)
            bolumler.Add(new("Aylara göre", new() { new("Ay", 1), new("Gelir", 110, true), new("Gider", 110, true), new("Fark", 110, true) },
                r.Aylik.Select(a => new[] { a.AyMetni, a.GelirMetni, a.GiderMetni, a.FarkMetni }).ToList()));
        TabloCiktisi.Yazdir("GELİR · GİDER RAPORU", donem, bolumler, yatay: false,
            imzalar: new[] { "Sayman", "Şube Başkanı", "Denetim Kurulu" },
            not: (r.OnaysizKayit > 0 ? $"Dikkat: dönemde {r.OnaysizKayit} kayıt onaysızdır. " : "") +
                 "Bu rapor şube içi mali takip amacıyla Çukurova Gönüllü programından hazırlanmıştır.");
    }
}
