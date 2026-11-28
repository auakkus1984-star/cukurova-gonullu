using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Models;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class YaziPenceresi : Window
{
    public ResmiYazi? Olusan { get; private set; }

    public YaziPenceresi()
    {
        InitializeComponent();
        Tur.ItemsSource = Yazi_.Turler.Select(t => new KeyValuePair<string, string>(t.Kod, t.Ad)).ToList();
        Muhatap.ItemsSource = Yazi_.Muhataplar;
        Muhatap.Text = "ÇUKUROVA KAYMAKAMLIĞINA";
        Baslangic.SelectedDate = DateTime.Today.AddDays(14);
        Tur.SelectedIndex = 0;
    }

    private void Tur_Changed(object sender, SelectionChangedEventArgs e)
    {
        var tur = Tur.SelectedValue as string;
        EtkinlikAlani.Visibility = tur is "OzelGun" or "Diger" ? Visibility.Visible : Visibility.Collapsed;
        EtkinlikEtiketi.Text = tur == "Diger" ? "Konu" : "Özel gün / etkinlik adı";
        AciklamaEtiketi.Text = tur switch
        {
            "OzelGun" => "Yapılacak etkinlik (ör. stant açılması ve kan bağışı etkinliği düzenlenmesi)",
            "Diger" => "Yazının metni",
            _ => "Ek açıklama (isteğe bağlı)"
        };
    }

    private async void Olustur_Click(object sender, RoutedEventArgs e)
    {
        if (Tur.SelectedValue is not string tur) return;
        if (string.IsNullOrWhiteSpace(Muhatap.Text)) { Ui.Bilgi("Muhatabı seçin veya yazın."); return; }
        if (tur != "Diger" && Baslangic.SelectedDate is null) { Ui.Bilgi("Etkinlik başlangıç tarihini seçin."); return; }
        static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        DateOnly? Gun(DatePicker d) => d.SelectedDate is DateTime t ? DateOnly.FromDateTime(t) : null;

        var govde = new
        {
            tur, muhatap = Muhatap.Text.Trim(), etkinlikAdi = Bos(EtkinlikAdi.Text),
            baslangic = Gun(Baslangic), bitis = Gun(Bitis) ?? Gun(Baslangic),
            saat = Bos(Saat.Text), yer = Bos(Yer.Text), aciklama = Bos(Aciklama.Text), ekler = Bos(Ekler.Text),
            imzaAdSoyad = (string?)null, imzaUnvan = (string?)null,
        };
        await Ui.Calistir(OlusturButonu, async () =>
        {
            Olusan = await ApiIstemci.Ornek.YaziOlusturAsync(govde);
            DialogResult = true;
        });
    }
}
