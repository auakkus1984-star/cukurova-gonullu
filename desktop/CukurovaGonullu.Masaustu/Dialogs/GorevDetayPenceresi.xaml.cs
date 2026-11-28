using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public class VideoOgesi
{
    public required Medya Medya { get; init; }
    public required string Etiket { get; init; }
}

public partial class GorevDetayPenceresi : Window
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private readonly Guid _id;
    private GorevDetay? _g;
    private BitmapImage? _imza;
    private readonly List<BitmapImage> _fotolar = new();

    /// <summary>Pencere kapanınca listenin yenilenmesi gerekiyor mu?</summary>
    public bool Degisti { get; private set; }

    public GorevDetayPenceresi(Guid id)
    {
        InitializeComponent();
        _id = id;
        Loaded += async (_, _) =>
        {
            try { await Yukle(); }
            catch (Exception ex) { Ui.Hata(ex); Close(); }
        };
    }

    private async Task Yukle()
    {
        var g = await _api.GorevAsync(_id);
        _g = g;
        Title = $"Görev {g.GorevNo}";
        GorevNo.Text = g.GorevNo;
        DurumRozet.Tag = g.Durum;
        DurumYazisi.Text = Etiket.Durum(g.Durum);
        AltBaslik.Text = $"Saha personeli: {g.Personel.AdSoyad}{(string.IsNullOrEmpty(g.Personel.Telefon) ? "" : " · " + g.Personel.Telefon)}";

        var h = g.Hane;
        HaneBilgi.Text = $"Dosya {h.DosyaNo} · {h.BasvuranAdSoyad}\n{h.Adres}\n{h.Yer}\nTelefon: {h.Telefon ?? "—"} · {h.KisiSayisi} kişi";
        KalemListe.ItemsSource = g.Kalemler;
        NotYazisi.Text = string.IsNullOrWhiteSpace(g.Not) ? "" : "Not: " + g.Not;
        NotYazisi.Visibility = string.IsNullOrWhiteSpace(g.Not) ? Visibility.Collapsed : Visibility.Visible;

        var akis = new List<KeyValuePair<string, string>> { new("Görev oluşturuldu", Etiket.Tarih(g.OlusturmaTarihi)) };
        if (g.UstlenmeTarihi is not null) akis.Add(new("Personel üstlendi", Etiket.Tarih(g.UstlenmeTarihi)));
        if (g.BaslamaTarihi is not null) akis.Add(new("Teslimata başlandı", Etiket.Tarih(g.BaslamaTarihi)));
        if (g.TamamlanmaTarihi is not null) akis.Add(new("Teslim edildi", Etiket.Tarih(g.TamamlanmaTarihi)));
        if (g.Durum == "Iptal") akis.Add(new("İptal edildi", g.IptalNedeni ?? ""));
        AkisListe.ItemsSource = akis;

        var acik = g.Durum is "Atandi" or "Ustlenildi" or "Basladi";
        var yonetici = _api.Ben!.GorevYonetebilir;
        IptalButonu.Visibility = acik && yonetici ? Visibility.Visible : Visibility.Collapsed;
        YenidenAtaButonu.Visibility = g.Durum is "Atandi" or "Ustlenildi" && yonetici ? Visibility.Visible : Visibility.Collapsed;

        var tamam = g.Durum == "Tamamlandi" && g.Teslim is not null;
        TutanakButonu.Visibility = tamam ? Visibility.Visible : Visibility.Collapsed;
        HaritaButonu.Visibility = tamam && g.Teslim!.TeslimEnlem is not null ? Visibility.Visible : Visibility.Collapsed;
        KanitAlani.Visibility = tamam ? Visibility.Visible : Visibility.Collapsed;
        KanitYok.Visibility = tamam ? Visibility.Collapsed : Visibility.Visible;
        if (!tamam) return;

        var t = g.Teslim!;
        TeslimBilgi.Text =
            $"Teslim alan: {t.TeslimAlanAdSoyad}\n" +
            $"Teslim zamanı: {Etiket.Tarih(g.TamamlanmaTarihi)}\n" +
            $"Konum: {t.TeslimEnlem:0.00000}, {t.TeslimBoylam:0.00000}" + (t.TeslimKonumHassasiyetMetre is null ? "" : $" (±{t.TeslimKonumHassasiyetMetre:0} m)") + "\n" +
            $"KVKK onayı: {(t.TeslimKvkkOnay ? "alındı ✓" : "yok")}";

        // Medyalar
        _fotolar.Clear();
        _imza = null;
        foreach (var m in g.Medyalar.Where(m => m.Tip is "Imza" or "Foto"))
        {
            try
            {
                var resim = ResimYap(await _api.MedyaAsync(m.Adres));
                if (m.Tip == "Imza") _imza ??= resim; else _fotolar.Add(resim);
            }
            catch { /* tek bir dosya açılamazsa diğerleri gösterilir */ }
        }
        ImzaResmi.Source = _imza;
        FotoListe.ItemsSource = _fotolar.ToList();

        var videolar = g.Medyalar.Where(m => m.Tip == "Video").Select((m, i) => new VideoOgesi
        {
            Medya = m, Etiket = $"▶  Video {i + 1} · {m.Boyut / 1024.0 / 1024.0:0.0} MB"
        }).ToList();
        VideoListe.ItemsSource = videolar;
        VideoYok.Visibility = videolar.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static BitmapImage ResimYap(byte[] veri)
    {
        var b = new BitmapImage();
        using var ms = new MemoryStream(veri);
        b.BeginInit();
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.StreamSource = ms;
        b.EndInit();
        b.Freeze();
        return b;
    }

    private void Foto_Click(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not BitmapImage b) return;
        var w = new Window
        {
            Title = $"{_g?.GorevNo} · Fotoğraf", Owner = this, Width = 1000, Height = 760,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Ui.Renk("#1C1B1A"),
            Content = new Image { Source = b, Stretch = System.Windows.Media.Stretch.Uniform, Margin = new Thickness(12) }
        };
        w.ShowDialog();
    }

    private async void Video_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not VideoOgesi v) return;
        await Ui.Calistir(sender as Button, async () =>
        {
            var veri = await _api.MedyaAsync(v.Medya.Adres);
            var uzanti = v.Medya.IcerikTipi switch { "video/webm" => ".webm", "video/3gpp" => ".3gp", _ => ".mp4" };
            var yol = Path.Combine(Path.GetTempPath(), $"CukurovaGonullu_{_g?.GorevNo}_{v.Medya.Id:N}{uzanti}");
            await File.WriteAllBytesAsync(yol, veri);
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        });
    }

    private void Harita_Click(object sender, RoutedEventArgs e)
    {
        if (_g?.Teslim is { TeslimEnlem: double en, TeslimBoylam: double boy }) Ui.HaritadaAc(en, boy);
    }

    private void Tutanak_Click(object sender, RoutedEventArgs e)
    {
        if (_g is null) return;
        try { TeslimTutanagi.Yazdir(_g, _imza, _fotolar); }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Iptal_Click(object sender, RoutedEventArgs e)
    {
        var d = new MetinDiyalogu("Görevi iptal et", "İptal nedeni", null, "Depodan ürün düşülmez; görev personelin listesinden kalkar.",
            cokSatir: true, zorunlu: true, tamamYazisi: "İptal et") { Owner = this };
        if (d.ShowDialog() != true) return;
        await Ui.Calistir(IptalButonu, async () =>
        {
            await _api.IptalAsync(_id, d.Deger);
            Degisti = true;
            await Yukle();
        });
    }

    private async void YenidenAta_Click(object sender, RoutedEventArgs e)
    {
        await Ui.Calistir(YenidenAtaButonu, async () =>
        {
            var personel = await _api.SahaPersoneliAsync();
            var secim = new PersonelSecPenceresi(personel.Where(p => p.Id != _g?.Personel.Id).ToList()) { Owner = this };
            if (secim.ShowDialog() != true || secim.Secilen is null) return;
            await _api.YenidenAtaAsync(_id, secim.Secilen.Id);
            Degisti = true;
            await Yukle();
        });
    }
}
