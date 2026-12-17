using System.Windows;
using System.Windows.Controls;
using FaturaYonetim.App.ViewModels;

namespace FaturaYonetim.App.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        IsVisibleChanged += OnIsVisibleChanged;
        Loaded += (_, _) => KullaniciBox.Focus();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is LoginViewModel oldVm)
        {
            oldVm.PasswordCleared -= OnPasswordCleared;
        }

        if (e.NewValue is LoginViewModel newVm)
        {
            newVm.PasswordCleared += OnPasswordCleared;
        }
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            KullaniciBox.Focus();
            KullaniciBox.SelectAll();
        }
    }

    private void OnPasswordCleared(object? sender, EventArgs e)
    {
        PasswordBox.Clear();
    }

    private void GirisButton_OnClick(object sender, RoutedEventArgs e)
    {
        SyncPassword();
    }

    private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        SyncPassword();
    }

    private void SyncPassword()
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Sifre = PasswordBox.Password;
        }
    }
}
