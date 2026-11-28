using System.Windows;

namespace CukurovaGonullu.Masaustu.Dialogs;

/// <summary>Tek satır/çok satır metin soran küçük pencere (not, iptal nedeni, sunucu adresi…).</summary>
public partial class MetinDiyalogu : Window
{
    private readonly bool _zorunlu;
    public string Deger => Kutu.Text.Trim();

    public MetinDiyalogu(string baslik, string etiket, string? baslangic = null, string? aciklama = null,
        bool cokSatir = false, bool zorunlu = false, string tamamYazisi = "Tamam")
    {
        InitializeComponent();
        Title = baslik;
        BaslikYazisi.Text = baslik;
        EtiketYazisi.Text = etiket;
        Kutu.Text = baslangic ?? "";
        AciklamaYazisi.Text = aciklama ?? "";
        AciklamaYazisi.Visibility = string.IsNullOrEmpty(aciklama) ? Visibility.Collapsed : Visibility.Visible;
        TamamButonu.Content = tamamYazisi;
        _zorunlu = zorunlu;
        if (cokSatir)
        {
            Kutu.AcceptsReturn = true;
            Kutu.TextWrapping = TextWrapping.Wrap;
            Kutu.Height = 90;
            Kutu.VerticalContentAlignment = VerticalAlignment.Top;
        }
        Loaded += (_, _) => { Kutu.Focus(); Kutu.SelectAll(); };
    }

    private void Tamam_Click(object sender, RoutedEventArgs e)
    {
        if (_zorunlu && Deger.Length == 0)
        {
            Kutu.Focus();
            return;
        }
        DialogResult = true;
    }
}
