using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Üye kartı: dernek üye giriş bildirgesindeki tüm bilgiler, fotoğraf, kurullar ve üyelik kararı.</summary>
public partial class UyePenceresi : Window
{
    private Uye? _mevcut;
    private byte[]? _foto;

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
        if (mevcut is null)
        {
            BasvuruTarihi.SelectedDate = DateTime.Today;
            FotoButonu.IsEnabled = false;
        }
        Loaded += async (_, _) =>
        {
            if (_mevcut is not null)
            {
                try
                {
                    // Ayrıntı (T.C. tam hâli dahil) ayrıca çekilir; görüntüleme denetim izine yazılır
                    _mevcut = await ApiIstemci.Ornek.UyeAsync(_mevcut.Id);
                    Yukle(_mevcut);
                    await FotoGosterAsync();
                }
                catch (Exception ex) { Ui.Hata(ex); }
            }
            AdSoyad.Focus();
        };
    }

    private void Yukle(Uye u)
    {
        AdSoyad.Text = u.AdSoyad;
        TcKimlikNo.Text = u.TcKimlikNo ?? "";
        BabaAdi.Text = u.BabaAdi ?? "";
        AnaAdi.Text = u.AnaAdi ?? "";
        DogumYeri.Text = u.DogumYeri ?? "";
        DogumTarihi.SelectedDate = u.DogumTarihi?.ToDateTime(TimeOnly.MinValue);
        Cinsiyet.Text = u.Cinsiyet ?? "";
        MedeniHal.Text = u.MedeniHal ?? "";
        KanGrubu.Text = u.KanGrubu ?? "";
        OgrenimDurumu.Text = u.OgrenimDurumu ?? "";
        NufusIl.Text = u.NufusIl ?? "";
        NufusIlce.Text = u.NufusIlce ?? "";
        NufusMahalleKoy.Text = u.NufusMahalleKoy ?? "";
        CiltNo.Text = u.CiltNo ?? "";
        AileSiraNo.Text = u.AileSiraNo ?? "";
        SiraNo.Text = u.SiraNo ?? "";
        Telefon.Text = u.Telefon ?? "";
        Eposta.Text = u.Eposta ?? "";
        Meslek.Text = u.Meslek ?? "";
        IsYeri.Text = u.IsYeri ?? "";
        IkametAdresi.Text = u.IkametAdresi ?? "";
        IsAdresi.Text = u.IsAdresi ?? "";
        UyeNo.Text = u.UyeNo ?? "";
        Unvan.Text = u.Unvan ?? "";
        BasvuruTarihi.SelectedDate = u.BasvuruTarihi?.ToDateTime(TimeOnly.MinValue);
        KararTarihi.SelectedDate = u.KararTarihi?.ToDateTime(TimeOnly.MinValue);
        KararNo.Text = u.KararNo ?? "";
        TavsiyeEden1.Text = u.TavsiyeEden1 ?? "";
        TavsiyeEden2.Text = u.TavsiyeEden2 ?? "";
        AyrilmaTarihi.SelectedDate = u.AyrilmaTarihi?.ToDateTime(TimeOnly.MinValue);
        AyrilmaNedeni.Text = u.AyrilmaNedeni ?? "";
        Notlar.Text = u.Notlar ?? "";
        EngelBeyani.IsChecked = u.EngelBeyani;
        KvkkOnay.IsChecked = u.KvkkOnay;
        UyelikYazisi.Text = u.AyrilmaTarihi is not null ? "Üyelikten ayrılmış" : u.KararTarihi is not null ? $"Üye · YK kararı {u.UyelikMetni}" : "Yönetim Kurulu kararı bekleniyor";
        FotoNotu.Text = "Vesikalık, yüz net görünür. Kare kırpılmaz; dikey fotoğraf önerilir.";
    }

    private static string? Bos(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static DateOnly? Tarih(DatePicker d) => d.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null;

    private Uye Topla() => new()
    {
            Id = _mevcut?.Id ?? Guid.Empty,
            AdSoyad = AdSoyad.Text.Trim(),
            TcKimlikNo = Bos(TcKimlikNo.Text),
            BabaAdi = Bos(BabaAdi.Text),
            AnaAdi = Bos(AnaAdi.Text),
            DogumYeri = Bos(DogumYeri.Text),
            DogumTarihi = Tarih(DogumTarihi),
            Cinsiyet = Bos(Cinsiyet.Text),
            MedeniHal = Bos(MedeniHal.Text),
            KanGrubu = Bos(KanGrubu.Text),
            OgrenimDurumu = Bos(OgrenimDurumu.Text),
            NufusIl = Bos(NufusIl.Text),
            NufusIlce = Bos(NufusIlce.Text),
            NufusMahalleKoy = Bos(NufusMahalleKoy.Text),
            CiltNo = Bos(CiltNo.Text),
            AileSiraNo = Bos(AileSiraNo.Text),
            SiraNo = Bos(SiraNo.Text),
            Telefon = Bos(Telefon.Text),
            Eposta = Bos(Eposta.Text),
            Meslek = Bos(Meslek.Text),
            IsYeri = Bos(IsYeri.Text),
            IkametAdresi = Bos(IkametAdresi.Text),
            IsAdresi = Bos(IsAdresi.Text),
            UyeNo = Bos(UyeNo.Text),
            Unvan = Bos(Unvan.Text),
            BasvuruTarihi = Tarih(BasvuruTarihi),
            KararTarihi = Tarih(KararTarihi),
            KararNo = Bos(KararNo.Text),
            TavsiyeEden1 = Bos(TavsiyeEden1.Text),
            TavsiyeEden2 = Bos(TavsiyeEden2.Text),
            AyrilmaTarihi = Tarih(AyrilmaTarihi),
            AyrilmaNedeni = Bos(AyrilmaNedeni.Text),
            Notlar = Bos(Notlar.Text),
            Aktif = AyrilmaTarihi.SelectedDate is null,
            EngelBeyani = EngelBeyani.IsChecked == true,
            KvkkOnay = KvkkOnay.IsChecked == true,
            FotoVar = _mevcut?.FotoVar ?? false,
            Kurullar = KurulKutulari.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList(),
    };

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AdSoyad.Text)) { Ui.Bilgi("Ad soyad yazın."); return; }
        var tc = TcKimlikNo.Text.Trim();
        if (tc.Length > 0 && (tc.Length != 11 || !tc.All(char.IsDigit))) { Ui.Bilgi("T.C. kimlik numarası 11 haneli olmalı."); return; }
        var u = Topla();
        await Ui.Calistir(KaydetButonu, async () =>
        {
            var yeni = _mevcut is null;
            _mevcut = await ApiIstemci.Ornek.UyeKaydetAsync(u);
            if (yeni)
            {
                Ui.Bilgi("Üye kaydedildi. İsterseniz şimdi fotoğraf ekleyip üye formunu yazdırabilirsiniz.");
                Title = BaslikYazisi.Text = _mevcut.AdSoyad;
                FotoButonu.IsEnabled = true;
                Yukle(_mevcut);
                return;
            }
            DialogResult = true;
        });
    }

    private async Task FotoGosterAsync()
    {
        _foto = null;
        if (_mevcut is { FotoVar: true })
        {
            try { _foto = await ApiIstemci.Ornek.UyeFotoAsync(_mevcut.Id); } catch { /* fotoğraf gelmezse boş kalır */ }
        }
        Foto.Source = _foto is null ? null : Ui.Resim(_foto);
        FotoYok.Visibility = _foto is null ? Visibility.Visible : Visibility.Collapsed;
        FotoButonu.Content = _foto is null ? "Fotoğraf ekle" : "Değiştir";
        FotoSilButonu.Visibility = _foto is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void Foto_Click(object sender, RoutedEventArgs e)
    {
        if (_mevcut is null) return;
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Üye fotoğrafı", Filter = "Fotoğraf (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (d.ShowDialog() != true) return;
        await Ui.Calistir(FotoButonu, async () =>
        {
            var jpeg = Ui.VesikalikJpeg(System.IO.File.ReadAllBytes(d.FileName));
            _mevcut = await ApiIstemci.Ornek.UyeFotoYukleAsync(_mevcut.Id, jpeg);
            await FotoGosterAsync();
        });
    }

    private async void FotoSil_Click(object sender, RoutedEventArgs e)
    {
        if (_mevcut is null || !Ui.Onay("Fotoğraf kaldırılsın mı?")) return;
        await Ui.Calistir(FotoSilButonu, async () => { _mevcut = await ApiIstemci.Ornek.UyeFotoSilAsync(_mevcut.Id); await FotoGosterAsync(); });
    }

    private void Form_Click(object sender, RoutedEventArgs e)
    {
        var u = Topla();
        UyeFormuCiktisi.Yazdir(u, _foto);
    }
}
