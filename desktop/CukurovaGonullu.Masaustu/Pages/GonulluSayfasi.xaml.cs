using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class GonulluSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private List<Basvuru> _hepsi = new();
    private Basvuru? _secili;
    private bool _hazir;

    public GonulluSayfasi()
    {
        InitializeComponent();
        _hazir = true;
    }

    public async Task YenileAsync()
    {
        var tag = (DurumFiltresi.SelectedItem as ComboBoxItem)?.Tag as string;
        _hepsi = await _api.BasvurularAsync(string.IsNullOrEmpty(tag) ? null : tag);
        Filtrele();
    }

    private void Filtrele()
    {
        var a = Arama.Text.Trim();
        var liste = string.IsNullOrEmpty(a)
            ? _hepsi
            : _hepsi.Where(b => $"{b.AdSoyad} {b.YeteneklerMetni} {b.Meslek} {b.Yer}".Contains(a, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Tablo.ItemsSource = liste;
        BosYazisi.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_secili is not null && liste.All(b => b.Id != _secili.Id)) DetayTemizle();
    }

    private async void Filtre_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_hazir) return;
        try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Arama_Changed(object sender, TextChangedEventArgs e) => Filtrele();

    private async void Tablo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tablo.SelectedItem is not Basvuru b) return;
        if (!_api.Ben!.GorevYonetebilir)
        {
            DetayGoster(b); // depo sorumlusu: maskeli liste bilgisi yeterli
            return;
        }
        try
        {
            var d = await _api.BasvuruAsync(b.Id); // tam bilgi (görüntüleme kayda geçer)
            DetayGoster(d);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void DetayGoster(Basvuru d)
    {
        _secili = d;
        SecimYok.Visibility = Visibility.Collapsed;
        DetayAlani.Visibility = Visibility.Visible;
        DAd.Text = d.AdSoyad;
        DRozet.Tag = d.Durum;
        DDurum.Text = d.DurumMetni;
        DSatirlar.ItemsSource = new List<KeyValuePair<string, string>>
        {
            new("T.C. kimlik no", d.TcKimlikNo),
            new("Telefon", d.Telefon),
            new("E-posta", d.Eposta ?? "—"),
            new("Doğum tarihi", d.DogumTarihi?.ToString("dd.MM.yyyy") ?? "—"),
            new("Kan grubu", d.KanGrubu ?? "—"),
            new("Meslek", d.Meslek ?? "—"),
            new("Yetenekler", d.Yetenekler.Count > 0 ? d.YeteneklerMetni : "—"),
            new("Müsaitlik", d.Musaitlik ?? "—"),
            new("Mahalle / ilçe", d.Yer.Length > 0 ? d.Yer : "—"),
            new("Başvuru tipi", d.TipMetni),
            new("Başvuru tarihi", d.TarihMetni),
            new("İnceleme notu", d.IncelemeNotu ?? "—"),
        };
        IslemButonlari.Visibility = d.Bekliyor && _api.Ben!.GorevYonetebilir ? Visibility.Visible : Visibility.Collapsed;
    }

    private void DetayTemizle()
    {
        _secili = null;
        DetayAlani.Visibility = Visibility.Collapsed;
        SecimYok.Visibility = Visibility.Visible;
    }

    private async void Onayla_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        var d = new MetinDiyalogu("Başvuruyu onayla", "Not (isteğe bağlı)", null,
            $"{_secili.AdSoyad} için saha personeli hesabı ve gönüllü kartı açılacak.", cokSatir: true, tamamYazisi: "Onayla")
        { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true) return;

        await Ui.Calistir(OnaylaButonu, async () =>
        {
            var c = await _api.OnaylaAsync(_secili.Id, null, d.Deger.Length > 0 ? d.Deger : null);
            var metin = $"Kullanıcı adı: {c.KullaniciAdi}\nGeçici şifre: {c.GeciciSifre}\nKart no: {c.KartNo}";
            try { Clipboard.SetText(metin); } catch { /* pano meşgulse önemli değil */ }
            Ui.Bilgi($"{_secili.AdSoyad} onaylandı.\n\n{metin}\n\nBu bilgiler panoya kopyalandı. Gönüllüye iletin; ilk girişte kendi şifresini belirleyecek. Geçici şifre bir daha gösterilmez.");
            DetayTemizle();
            await YenileAsync();
        });
    }

    private async void Reddet_Click(object sender, RoutedEventArgs e)
    {
        if (_secili is null) return;
        var d = new MetinDiyalogu("Başvuruyu reddet", "Neden (isteğe bağlı)", null, null, cokSatir: true, tamamYazisi: "Reddet")
        { Owner = Window.GetWindow(this) };
        if (d.ShowDialog() != true) return;
        await Ui.Calistir(ReddetButonu, async () =>
        {
            await _api.ReddetAsync(_secili.Id, d.Deger.Length > 0 ? d.Deger : null);
            DetayTemizle();
            await YenileAsync();
        });
    }
}
