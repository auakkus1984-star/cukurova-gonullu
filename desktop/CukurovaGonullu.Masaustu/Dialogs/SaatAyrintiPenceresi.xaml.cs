using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class SaatAyrintiPenceresi : Window
{
    private readonly SaatSatiri _kisi;
    private readonly int _yil;
    public bool Degisti { get; private set; }

    public SaatAyrintiPenceresi(SaatSatiri kisi, int yil)
    {
        InitializeComponent();
        _kisi = kisi;
        _yil = yil;
        Title = BaslikYazisi.Text = kisi.AdSoyad;
        SilButonu.IsEnabled = ApiIstemci.Ornek.Ben?.GorevYonetebilir == true;
        Loaded += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var l = await ApiIstemci.Ornek.SaatAyrintiAsync(_kisi.KullaniciId, _yil);
            Tablo.ItemsSource = l;
            AltYazi.Text = $"{_yil} · {l.Count} kayıt · toplam {l.Sum(x => x.Saat).ToString("0.##", Etiket.Tr)} saat";
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async void Sil_Click(object sender, RoutedEventArgs e)
    {
        if (Tablo.SelectedItem is not SaatAyrinti s) { Ui.Bilgi("Silinecek kaydı seçin."); return; }
        if (s.ManuelId is not { } id) { Ui.Bilgi("Otomatik hesaplanan kayıtlar silinemez (teslimat veya çağrı kaydından gelir)."); return; }
        if (!Ui.Onay($"{s.TarihMetni} · {s.Aciklama} ({s.SaatMetni} saat) silinsin mi?")) return;
        await Ui.Calistir(SilButonu, async () => { await ApiIstemci.Ornek.SaatSilAsync(id); Degisti = true; await YukleAsync(); });
    }
}
