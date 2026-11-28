using System.Windows;
using System.Windows.Input;
using CukurovaGonullu.Masaustu.Models;

namespace CukurovaGonullu.Masaustu.Dialogs;

public partial class PersonelSecPenceresi : Window
{
    public SahaPersoneli? Secilen => Liste.SelectedItem as SahaPersoneli;

    public PersonelSecPenceresi(List<SahaPersoneli> personel)
    {
        InitializeComponent();
        Liste.ItemsSource = personel.OrderBy(p => p.AcikGorev).ThenBy(p => p.AdSoyad).ToList();
    }

    private void Tamam_Click(object sender, RoutedEventArgs e)
    {
        if (Secilen is not null) DialogResult = true;
    }

    private void Liste_DoubleClick(object sender, MouseButtonEventArgs e) => Tamam_Click(sender, e);
}
