using System.Windows;
using System.Windows.Controls;
using CukurovaGonullu.Masaustu.Services;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Kan bağışı veya afet / acil toplanma çağrısı açar.</summary>
public partial class CagriPenceresi : Window
{
    public static readonly string[] KanGruplari = ["0-", "0+", "A-", "A+", "B-", "B+", "AB-", "AB+"];

    private static readonly Dictionary<string, string[]> Uygun = new()
    {
        ["0-"] = ["0-"], ["0+"] = ["0-", "0+"], ["A-"] = ["0-", "A-"], ["A+"] = ["0-", "0+", "A-", "A+"],
        ["B-"] = ["0-", "B-"], ["B+"] = ["0-", "0+", "B-", "B+"], ["AB-"] = ["0-", "A-", "B-", "AB-"],
        ["AB+"] = ["0-", "0+", "A-", "A+", "B-", "B+", "AB-", "AB+"],
    };

    private readonly string _tip;
    public Guid AcilanId { get; private set; }

    public CagriPenceresi(string tip)
    {
        InitializeComponent();
        _tip = tip;
        var kan = tip == "KanBagisi";
        Title = BaslikYazisi.Text = kan ? "Acil kan bağışı çağrısı" : "Afet / acil toplanma çağrısı";
        AltYazi.Text = kan
            ? "Yalnızca hastaya kan verebilecek gruptaki aktif gönüllülere bildirim gider."
            : "Tüm aktif gönüllülere bildirim gider. Gönüllüler geliyorum / yoldayım / vardım / gelemiyorum diye yanıtlar.";
        KanAlani.Visibility = kan ? Visibility.Visible : Visibility.Collapsed;
        YerEtiketi.Text = kan ? "Hastane" : "Toplanma noktası";
        KanGrubu.ItemsSource = KanGruplari;
        Baslik.Text = kan ? "Acil kan ihtiyacı" : "Acil toplanma: tüm gönüllüler şubeye";
        Yer.Text = kan ? "" : "Kızılay Adana Çukurova Şubesi";
        Loaded += (_, _) => { if (kan) KanGrubu.Focus(); else Baslik.Focus(); };
    }

    private void KanGrubu_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (KanGrubu.SelectedItem is not string g) return;
        UygunYazisi.Text = $"Bağış yapabilecek gruplar: {string.Join(", ", Uygun[g])}";
        if (Baslik.Text.StartsWith("Acil kan ihtiyacı")) Baslik.Text = $"Acil kan ihtiyacı · {g}";
    }

    private async void Gonder_Click(object sender, RoutedEventArgs e)
    {
        var kan = _tip == "KanBagisi";
        if (kan && KanGrubu.SelectedItem is null) { Ui.Bilgi("Hastanın kan grubunu seçin."); return; }
        if (string.IsNullOrWhiteSpace(Baslik.Text)) { Ui.Bilgi("Başlık yazın."); return; }
        if (!Ui.Onay(kan ? "Uygun kan grubundaki gönüllülere bildirim gönderilsin mi?" : "TÜM aktif gönüllülere acil toplanma bildirimi gönderilsin mi?")) return;

        await Ui.Calistir(GonderButonu, async () =>
        {
            var c = await ApiIstemci.Ornek.CagriAcAsync(_tip, Baslik.Text.Trim(), Bos(Aciklama.Text),
                kan ? (string)KanGrubu.SelectedItem! : null, Bos(Yer.Text));
            AcilanId = c.Id;
            Ui.Bilgi(c.HedefSayisi > 0
                ? $"Çağrı {c.HedefSayisi} gönüllüye gönderildi. Yanıtlar Çağrılar ekranına canlı düşecek."
                : kan ? "Çağrı açıldı ama sistemde bu kan grubuna uygun aktif gönüllü bulunamadı. Gönüllülerin kan grubu, Kullanıcılar ekranından girilebilir."
                      : "Çağrı açıldı ama sistemde aktif gönüllü yok.");
            DialogResult = true;
        });
    }

    private static string? Bos(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
