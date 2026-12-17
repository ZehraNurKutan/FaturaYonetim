using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Services.Implementations;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IKullaniciService _kullaniciService;
    private readonly UserSession _session;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GirisCommand))]
    private string _kullaniciAdi = KullaniciService.DefaultUserName;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GirisCommand))]
    private string _sifre = string.Empty;

    [ObservableProperty]
    private string _hataMesaji = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GirisCommand))]
    private bool _isBusy;

    public bool HasHata => !string.IsNullOrWhiteSpace(HataMesaji);

    public string VarsayilanBilgi =>
        $"İlk giriş: {KullaniciService.DefaultUserName} / {KullaniciService.DefaultPassword}";

    public event EventHandler? LoginSucceeded;
    public event EventHandler? PasswordCleared;

    public LoginViewModel(IKullaniciService kullaniciService, UserSession session)
    {
        _kullaniciService = kullaniciService;
        _session = session;
    }

    [RelayCommand(CanExecute = nameof(CanGiris))]
    private async Task GirisAsync()
    {
        HataMesaji = string.Empty;
        OnPropertyChanged(nameof(HasHata));

        try
        {
            IsBusy = true;
            var kullanici = await _kullaniciService.AuthenticateAsync(KullaniciAdi, Sifre);
            if (kullanici is null)
            {
                HataMesaji = "Kullanıcı adı veya şifre hatalı.";
                OnPropertyChanged(nameof(HasHata));
                return;
            }

            _session.SignIn(kullanici);
            ResetForm(keepUserName: true);
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            HataMesaji = ex.Message;
            OnPropertyChanged(nameof(HasHata));
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void ResetForm(bool keepUserName)
    {
        if (!keepUserName)
        {
            KullaniciAdi = KullaniciService.DefaultUserName;
        }

        Sifre = string.Empty;
        HataMesaji = string.Empty;
        OnPropertyChanged(nameof(HasHata));
        PasswordCleared?.Invoke(this, EventArgs.Empty);
    }

    private bool CanGiris() =>
        !IsBusy &&
        !string.IsNullOrWhiteSpace(KullaniciAdi) &&
        !string.IsNullOrWhiteSpace(Sifre);
}
