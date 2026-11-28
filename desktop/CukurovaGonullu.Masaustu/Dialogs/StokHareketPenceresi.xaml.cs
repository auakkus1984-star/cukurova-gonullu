using System.Windows;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class StokHareketPenceresi : Window
{
    private readonly Urun _urun;
    private readonly string _tip;

    public StokHareketPenceresi(Urun urun, string tip)
    {
        InitializeComponent();
        _urun = urun;
        _tip = tip;
        Title = BaslikYazisi.Text = tip switch { "Giris" => "Stok girişi", "Cikis" => "Stok çıkışı", _ => "Sayım" };
        UrunYazisi.Text = $"{urun.Ad} · depoda {urun.StokMetni}";
        MiktarEtiketi.Text = tip == "Sayim" ? $"Sayılan gerçek miktar ({urun.Birim})" : $"Miktar ({urun.Birim})";
        if (tip == "Sayim") Miktar.Text = urun.StokMiktari.ToString("0.##", Ui.Tr);
        BagisciAlani.Visibility = tip == "Giris" ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) =>
        {
            Miktar.Focus();
            Miktar.SelectAll();
            if (tip != "Giris") return;
            try { BagisciSecimi.ItemsSource = await ApiIstemci.Ornek.BagiscilarAsync(); }
            catch { /* bağışçı listesi gelmezse giriş yine yapılabilir */ }
        };
    }

    private void YeniBagisci_Click(object sender, RoutedEventArgs e)
    {
        var d = new BagisciPenceresi(null) { Owner = this };
        if (d.ShowDialog() != true || d.Kaydedilen is null) return;
        var liste = (BagisciSecimi.ItemsSource as List<Bagisci>) ?? new List<Bagisci>();
        liste = liste.Append(d.Kaydedilen).OrderBy(b => b.Ad).ToList();
        BagisciSecimi.ItemsSource = liste;
        BagisciSecimi.SelectedItem = d.Kaydedilen;
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Ondalik(Miktar.Text, out var m) || m < 0 || (_tip != "Sayim" && m == 0))
        {
            Ui.Bilgi("Geçerli bir miktar yazın.");
            return;
        }
        if (_tip == "Cikis" && m > _urun.StokMiktari &&
            !Ui.Onay($"Depoda {_urun.StokMetni} görünüyor. Yine de {m:0.##} {_urun.Birim} çıkış yapılsın mı?")) return;

        await Ui.Calistir(KaydetButonu, async () =>
        {
            await ApiIstemci.Ornek.StokHareketAsync(_urun.Id, _tip, m, string.IsNullOrWhiteSpace(Aciklama.Text) ? null : Aciklama.Text.Trim(),
                _tip == "Giris" ? (BagisciSecimi.SelectedItem as Bagisci)?.Id : null);
            DialogResult = true;
        });
    }
}
