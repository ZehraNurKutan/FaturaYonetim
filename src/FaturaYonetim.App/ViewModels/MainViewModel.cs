using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.App.Theming;
using FaturaYonetim.Core.Enums;
using MaterialDesignThemes.Wpf;

namespace FaturaYonetim.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly MusterilerViewModel _musterilerViewModel;
    private readonly UrunlerViewModel _urunlerViewModel;
    private readonly SiparislerViewModel _siparislerViewModel;
    private readonly FaturalarViewModel _faturalarViewModel;
    private readonly RaporlarViewModel _raporlarViewModel;
    private readonly KullanicilarViewModel _kullanicilarViewModel;
    private readonly YedeklerViewModel _yedeklerViewModel;
    private readonly UserSession _session;
    private readonly IDialogService _dialogService;

    public LoginViewModel Login { get; }

    [ObservableProperty]
    private ObservableObject _currentView;

    [ObservableProperty]
    private string _currentTitle = "Ana sayfa";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeToggleText))]
    [NotifyPropertyChangedFor(nameof(ThemeIconKind))]
    private bool _isDarkTheme;

    [ObservableProperty]
    private string _currentNavKey = "Dashboard";

    [ObservableProperty]
    private bool _isAuthenticated;

    public string ThemeToggleText => IsDarkTheme ? "Açık tema" : "Koyu tema";

    public PackIconKind ThemeIconKind => IsDarkTheme ? PackIconKind.WhiteBalanceSunny : PackIconKind.WeatherNight;

    public string KullaniciAdi => _session.GorunenAd;

    public string KullaniciRolMetni => _session.RolMetni;

    public bool IsAdmin => _session.Rol == KullaniciRol.Admin;

    public string KullanicilarNavLabel => IsAdmin ? "Kullanıcılar" : "Hesabım";

    public MainViewModel(
        DashboardViewModel dashboardViewModel,
        MusterilerViewModel musterilerViewModel,
        UrunlerViewModel urunlerViewModel,
        SiparislerViewModel siparislerViewModel,
        FaturalarViewModel faturalarViewModel,
        RaporlarViewModel raporlarViewModel,
        KullanicilarViewModel kullanicilarViewModel,
        YedeklerViewModel yedeklerViewModel,
        LoginViewModel loginViewModel,
        UserSession session,
        IDialogService dialogService)
    {
        _dashboardViewModel = dashboardViewModel;
        _musterilerViewModel = musterilerViewModel;
        _urunlerViewModel = urunlerViewModel;
        _siparislerViewModel = siparislerViewModel;
        _faturalarViewModel = faturalarViewModel;
        _raporlarViewModel = raporlarViewModel;
        _kullanicilarViewModel = kullanicilarViewModel;
        _yedeklerViewModel = yedeklerViewModel;
        _session = session;
        _dialogService = dialogService;
        Login = loginViewModel;
        _currentView = _dashboardViewModel;

        Login.LoginSucceeded += OnLoginSucceeded;
        _session.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(KullaniciAdi));
            OnPropertyChanged(nameof(KullaniciRolMetni));
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(KullanicilarNavLabel));
        };
    }

    [RelayCommand]
    private void Navigate(string destination)
    {
        CurrentNavKey = destination;

        switch (destination)
        {
            case "Dashboard":
                CurrentView = _dashboardViewModel;
                CurrentTitle = "Ana sayfa";
                _ = _dashboardViewModel.LoadAsync();
                break;
            case "Musteriler":
                CurrentView = _musterilerViewModel;
                CurrentTitle = "Müşteri Yönetimi";
                _ = _musterilerViewModel.LoadAsync();
                break;
            case "Urunler":
                CurrentView = _urunlerViewModel;
                CurrentTitle = "Ürün / Stok Yönetimi";
                _ = _urunlerViewModel.LoadAsync();
                break;
            case "Siparisler":
                CurrentView = _siparislerViewModel;
                CurrentTitle = "Siparişler";
                _ = _siparislerViewModel.LoadAsync();
                break;
            case "Faturalar":
                CurrentView = _faturalarViewModel;
                CurrentTitle = "Faturalar";
                _ = _faturalarViewModel.LoadAsync();
                break;
            case "Raporlar":
                CurrentView = _raporlarViewModel;
                CurrentTitle = "Raporlar";
                _ = _raporlarViewModel.LoadAsync();
                break;
            case "Kullanicilar":
                CurrentView = _kullanicilarViewModel;
                CurrentTitle = KullanicilarNavLabel;
                _ = _kullanicilarViewModel.LoadAsync();
                break;
            case "Yedek":
                CurrentView = _yedeklerViewModel;
                CurrentTitle = "Yedek";
                _yedeklerViewModel.Load();
                break;
        }
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        ThemeManager.Apply(IsDarkTheme, animate: true);
    }

    [RelayCommand]
    private void Cikis()
    {
        if (!_dialogService.Confirm("Oturum kapatılsın mı?", "Çıkış"))
        {
            return;
        }

        _session.SignOut();
        Login.ResetForm(keepUserName: true);
        IsAuthenticated = false;
        Navigate("Dashboard");
    }

    private void OnLoginSucceeded(object? sender, EventArgs e)
    {
        IsAuthenticated = true;
        Navigate("Dashboard");
    }
}
