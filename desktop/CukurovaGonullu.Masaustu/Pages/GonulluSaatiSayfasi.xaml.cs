using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Dialogs;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;
using CukurovaGonullu.Masaustu.Views;

namespace CukurovaGonullu.Masaustu.Pages;

public partial class GonulluSaatiSayfasi : UserControl, IYenilenebilir
{
    private readonly ApiIstemci _api = ApiIstemci.Ornek;
    private List<SaatSatiri> _liste = new();
    private bool _hazir;

    public GonulluSaatiSayfasi()
    {
        InitializeComponent();
        Yil.ItemsSource = Enumerable.Range(0, 5).Select(i => (DateTime.Today.Year - i).ToString()).ToList();
        Yil.SelectedIndex = 0;
        _hazir = true;
    }

    private int SeciliYil => int.Parse((string)Yil.SelectedItem);

    public async Task YenileAsync()
    {
        _liste = await _api.GonulluSaatleriAsync(SeciliYil);
        for (var i = 0; i < _liste.Count; i++) _liste[i].Sira = _liste[i].Toplam > 0 ? i + 1 : 0;
        Tablo.ItemsSource = _liste;
        var aktif = _liste.Count(x => x.Toplam > 0);
        Ozet.Text = $"{SeciliYil}: {aktif} gönüllü toplam {_liste.Sum(x => x.Toplam).ToString("0.##", Etiket.Tr)} saat hizmet verdi · " +
                    $"{_liste.Sum(x => x.TeslimatSayisi)} teslimat · {_liste.Sum(x => x.CagriKatilim)} çağrı katılımı";
    }

    private async Task Yukle() { try { await YenileAsync(); } catch (Exception ex) { Ui.Hata(ex); } }

    private async void Yil_Changed(object sender, SelectionChangedEventArgs e) { if (_hazir) await Yukle(); }

    private async void SaatEkle_Click(object sender, RoutedEventArgs e)
    {
        var w = new SaatPenceresi(_liste, Tablo.SelectedItem as SaatSatiri) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) await Yukle();
    }

    private async void Ayrinti_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not SaatSatiri s) { Ui.Bilgi("Listeden bir gönüllü seçin."); return; }
        var w = new SaatAyrintiPenceresi(s, SeciliYil) { Owner = Window.GetWindow(this) };
        w.ShowDialog();
        if (w.Degisti) await Yukle();
    }

    private async void Belge_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not SaatSatiri s) { Ui.Bilgi("Belge verilecek gönüllüyü listeden seçin."); return; }
        if (s.Toplam <= 0 && !Ui.Onay($"{s.AdSoyad} için {SeciliYil} yılında kayıtlı saat yok. Yine de belge hazırlansın mı?")) return;
        if (!Ui.Onay($"{s.AdSoyad} adına {SeciliYil} yılı teşekkür belgesi ({s.ToplamMetni}) düzenlensin mi?\nBelgeye internetten doğrulanabilen bir kod basılır.")) return;
        try
        {
            var b = await _api.BelgeOlusturAsync(s.KullaniciId, SeciliYil);
            TesekkurBelgesiCiktisi.Yazdir(b);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Liste_Click(object sender, RoutedEventArgs e)
    {
        var l = _liste.Where(x => x.Toplam > 0).ToList();
        if (l.Count == 0) { Ui.Bilgi("Bu yıl için kayıtlı saat yok."); return; }
        var sutunlar = new List<TabloCiktisi.Sutun> { new("Sıra", 40), new("Gönüllü", 1.6), new("Kart no", 90), new("Teslimat", 100), new("Çağrı", 90), new("Elle", 70), new("Toplam", 90, true) };
        var satirlar = l.Select(x => new[] { x.Sira.ToString(), x.AdSoyad, x.KartNo ?? "", x.TeslimatMetni, x.CagriMetni, x.ManuelMetni, x.ToplamMetni }).ToList();
        TabloCiktisi.Yazdir("GÖNÜLLÜ HİZMET SAATLERİ", $"{SeciliYil} yılı",
            new() { new("", sutunlar, satirlar, new[] { "", "TOPLAM", "", "", "", "", l.Sum(x => x.Toplam).ToString("0.##", Etiket.Tr) + " saat" }) },
            yatay: false, imzalar: new[] { "Gönüllü Koordinatörü", "Şube Başkanı" });
    }
}
