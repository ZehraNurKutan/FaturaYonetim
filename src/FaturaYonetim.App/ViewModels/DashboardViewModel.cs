using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IRaporService _raporService;
    private readonly IDialogService _dialogService;

    public ObservableCollection<HareketSatiri> SonSiparisler { get; } = new();
    public ObservableCollection<HareketSatiri> SonFaturalar { get; } = new();
    public ObservableCollection<KritikStokSatiri> KritikStoklar { get; } = new();

    [ObservableProperty]
    private int _bugunSiparisAdedi;

    [ObservableProperty]
    private decimal _bugunCiro;

    [ObservableProperty]
    private int _bekleyenFaturaAdedi;

    [ObservableProperty]
    private decimal _bekleyenFaturaTutari;

    [ObservableProperty]
    private int _acikSiparisAdedi;

    [ObservableProperty]
    private int _kritikStokAdedi;

    [ObservableProperty]
    private int _toplamMusteri;

    [ObservableProperty]
    private int _toplamUrun;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasKritikStok => KritikStokAdedi > 0;
    public bool HasSonSiparis => SonSiparisler.Count > 0;
    public bool HasSonFatura => SonFaturalar.Count > 0;
    public bool HasKritikListe => KritikStoklar.Count > 0;

    public DashboardViewModel(IRaporService raporService, IDialogService dialogService)
    {
        _raporService = raporService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var ozet = await _raporService.GetDashboardAsync();

            BugunSiparisAdedi = ozet.BugunSiparisAdedi;
            BugunCiro = ozet.BugunCiro;
            BekleyenFaturaAdedi = ozet.BekleyenFaturaAdedi;
            BekleyenFaturaTutari = ozet.BekleyenFaturaTutari;
            AcikSiparisAdedi = ozet.AcikSiparisAdedi;
            KritikStokAdedi = ozet.KritikStokAdedi;
            ToplamMusteri = ozet.ToplamMusteri;
            ToplamUrun = ozet.ToplamUrun;

            Replace(SonSiparisler, ozet.SonSiparisler);
            Replace(SonFaturalar, ozet.SonFaturalar);
            Replace(KritikStoklar, ozet.KritikStoklar);

            OnPropertyChanged(nameof(HasKritikStok));
            OnPropertyChanged(nameof(HasSonSiparis));
            OnPropertyChanged(nameof(HasSonFatura));
            OnPropertyChanged(nameof(HasKritikListe));
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Ana sayfa");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
