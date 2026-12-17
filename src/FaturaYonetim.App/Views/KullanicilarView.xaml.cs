using System.Windows;
using System.Windows.Controls;
using FaturaYonetim.App.ViewModels;

namespace FaturaYonetim.App.Views;

public partial class KullanicilarView : UserControl
{
    public KullanicilarView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is KullanicilarViewModel oldVm)
        {
            oldVm.PasswordsCleared -= OnPasswordsCleared;
        }

        if (e.NewValue is KullanicilarViewModel newVm)
        {
            newVm.PasswordsCleared += OnPasswordsCleared;
        }
    }

    private void OnPasswordsCleared(object? sender, EventArgs e)
    {
        MevcutSifreBox.Clear();
        SifreBox.Clear();
        SifreTekrarBox.Clear();
    }

    private void MevcutSifreBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is KullanicilarViewModel vm)
        {
            vm.FormMevcutSifre = MevcutSifreBox.Password;
        }
    }

    private void SifreBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is KullanicilarViewModel vm)
        {
            vm.FormSifre = SifreBox.Password;
        }
    }

    private void SifreTekrarBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is KullanicilarViewModel vm)
        {
            vm.FormSifreTekrar = SifreTekrarBox.Password;
        }
    }
}
