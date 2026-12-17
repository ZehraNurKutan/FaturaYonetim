using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Converters;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public sealed record OdemeSecenegi(OdemeDurumu Deger, string Ad);

public sealed record OdemeFiltreSecenegi(OdemeDurumu? Deger, string Ad);

public sealed record SiparisSecenegi(Siparis Siparis, string Ad);

public partial class FaturaKalemSatiri : ObservableObject
{
    public string UrunAdi { get; init; } = string.Empty;
    public decimal Miktar { get; init; }
    public decimal BirimFiyat { get; init; }
    public decimal KdvOrani { get; init; }
    public decimal AraToplam { get; init; }
}

public partial class FaturalarViewModel : ObservableObject
{
    private readonly IFaturaService _faturaService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IFaturaPdfService _pdfService;
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionSync;
    private Fatura? _detayFatura;

    public ObservableCollection<Fatura> Faturalar { get; } = new();
    public ObservableCollection<SiparisSecenegi> FaturalanabilirSiparisler { get; } = new();
    public ObservableCollection<FaturaKalemSatiri> Kalemler { get; } = new();

    public IReadOnlyList<OdemeSecenegi> OdemeSecenekleri { get; } =
        Enum.GetValues<OdemeDurumu>()
            .Select(x => new OdemeSecenegi(x, OdemeDurumuConverter.ToText(x)))
            .ToList();

    public IReadOnlyList<OdemeFiltreSecenegi> OdemeFiltreleri { get; } =
        new[] { new OdemeFiltreSecenegi(null, "Tüm ödemeler") }
            .Concat(Enum.GetValues<OdemeDurumu>().Select(x => new OdemeFiltreSecenegi(x, OdemeDurumuConverter.ToText(x))))
            .ToList();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OdemeFiltreSecenegi _seciliOdemeFiltresi = new(null, "Tüm ödemeler");

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SilCommand))]
    [NotifyCanExecuteChangedFor(nameof(PdfAktarCommand))]
    [NotifyCanExecuteChangedFor(nameof(OdemeGuncelleCommand))]
    private Fatura? _selectedFatura;

    [ObservableProperty]
    private SiparisSecenegi? _seciliSiparis;

    [ObservableProperty]
    private string _detayFaturaNo = string.Empty;

    [ObservableProperty]
    private string _detayMusteri = string.Empty;

    [ObservableProperty]
    private string _detayTarih = string.Empty;

    [ObservableProperty]
    private string _detayAraToplam = string.Empty;

    [ObservableProperty]
    private string _detayKdv = string.Empty;

    [ObservableProperty]
    private string _detayGenelToplam = string.Empty;

    [ObservableProperty]
    private OdemeDurumu _formOdemeDurumu = OdemeDurumu.Bekliyor;

    [ObservableProperty]
    private bool _isBusy;

    public int KayitSayisi => Faturalar.Count;
    public bool HasDetay => _detayFatura is not null;

    public FaturalarViewModel(
        IFaturaService faturaService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        IFaturaPdfService pdfService)
    {
        _faturaService = faturaService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _pdfService = pdfService;
        _seciliOdemeFiltresi = OdemeFiltreleri[0];
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        await ReloadAsync();
        await LoadFaturalanabilirAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ReloadAsync();

    partial void OnSeciliOdemeFiltresiChanged(OdemeFiltreSecenegi value) => _ = ReloadAsync();

    partial void OnSelectedFaturaChanged(Fatura? value)
    {
        if (_suppressSelectionSync)
        {
            return;
        }

        if (value is null)
        {
            ClearDetay();
            return;
        }

        _ = ShowDetayAsync(value.Id);
    }

    [RelayCommand]
    private async Task FaturaOlusturAsync()
    {
        if (SeciliSiparis is null)
        {
            _dialogService.Warn("Faturalamak için bir sipariş seçin.", "Fatura");
            return;
        }

        try
        {
            IsBusy = true;
            var fatura = await _faturaService.CreateFromSiparisAsync(SeciliSiparis.Siparis.Id);
            _dialogService.Info($"{fatura.FaturaNo} oluşturuldu. Genel toplam {fatura.GenelToplam:N2} ₺", "Fatura");
            await LoadAsync();
            SelectById(fatura.Id);
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Fatura hatası");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task OdemeGuncelleAsync()
    {
        if (SelectedFatura is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _faturaService.UpdateOdemeDurumuAsync(SelectedFatura.Id, FormOdemeDurumu);
            _dialogService.Info($"Ödeme durumu: {OdemeDurumuConverter.ToText(FormOdemeDurumu)}", "Fatura");
            await ReloadAsync();
            SelectById(SelectedFatura.Id);
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Güncelleme hatası");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task PdfAktarAsync()
    {
        if (SelectedFatura is null)
        {
            return;
        }

        var detay = _detayFatura ?? await _faturaService.GetByIdAsync(SelectedFatura.Id);
        if (detay is null)
        {
            return;
        }

        var path = _fileDialogService.SaveFile(
            "Faturayı PDF olarak kaydet",
            "PDF dosyası|*.pdf",
            $"{detay.FaturaNo}.pdf");
        if (path is null)
        {
            return;
        }

        try
        {
            _pdfService.Export(detay, path);
            if (_dialogService.Confirm("PDF kaydedildi. Dosya açılsın mı?", "PDF"))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "PDF hatası");
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task SilAsync()
    {
        if (SelectedFatura is null)
        {
            return;
        }

        if (!_dialogService.Confirm($"{SelectedFatura.FaturaNo} silinsin mi?", "Silme onayı"))
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _faturaService.DeleteAsync(SelectedFatura.Id);
            ClearDetay();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Silme hatası");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool HasSelection() => SelectedFatura is not null && !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        FaturaOlusturCommand.NotifyCanExecuteChanged();
        OdemeGuncelleCommand.NotifyCanExecuteChanged();
        PdfAktarCommand.NotifyCanExecuteChanged();
        SilCommand.NotifyCanExecuteChanged();
    }

    private async Task ShowDetayAsync(int id)
    {
        var fatura = await _faturaService.GetByIdAsync(id);
        _detayFatura = fatura;
        if (fatura is null)
        {
            ClearDetay();
            return;
        }

        var tr = CultureInfo.GetCultureInfo("tr-TR");
        DetayFaturaNo = fatura.FaturaNo;
        DetayMusteri = fatura.Siparis.Musteri.TamAd;
        DetayTarih = fatura.FaturaTarihi.ToString("dd.MM.yyyy");
        DetayAraToplam = fatura.ToplamTutar.ToString("N2", tr) + " ₺";
        DetayKdv = fatura.KDVTutari.ToString("N2", tr) + " ₺";
        DetayGenelToplam = fatura.GenelToplam.ToString("N2", tr) + " ₺";
        FormOdemeDurumu = fatura.OdemeDurumu;

        Kalemler.Clear();
        foreach (var kalem in fatura.Siparis.Kalemler)
        {
            Kalemler.Add(new FaturaKalemSatiri
            {
                UrunAdi = kalem.Urun?.UrunAdi ?? $"Ürün #{kalem.UrunId}",
                Miktar = kalem.Miktar,
                BirimFiyat = kalem.BirimFiyat,
                KdvOrani = kalem.Urun?.KDVOrani ?? 0,
                AraToplam = kalem.AraToplam
            });
        }

        OnPropertyChanged(nameof(HasDetay));
    }

    private void ClearDetay()
    {
        _detayFatura = null;
        DetayFaturaNo = string.Empty;
        DetayMusteri = string.Empty;
        DetayTarih = string.Empty;
        DetayAraToplam = string.Empty;
        DetayKdv = string.Empty;
        DetayGenelToplam = string.Empty;
        FormOdemeDurumu = OdemeDurumu.Bekliyor;
        Kalemler.Clear();
        OnPropertyChanged(nameof(HasDetay));
    }

    private async Task ReloadAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            IsBusy = true;
            var list = await _faturaService.SearchAsync(SearchText, SeciliOdemeFiltresi.Deger, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            Faturalar.Clear();
            foreach (var fatura in list)
            {
                Faturalar.Add(fatura);
            }

            OnPropertyChanged(nameof(KayitSayisi));
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            IsBusy = false;
            NotifySelectionCommands();
        }
    }

    private async Task LoadFaturalanabilirAsync()
    {
        var siparisler = await _faturaService.GetFaturalanabilirSiparislerAsync();
        FaturalanabilirSiparisler.Clear();
        foreach (var siparis in siparisler)
        {
            FaturalanabilirSiparisler.Add(new SiparisSecenegi(
                siparis,
                $"#{siparis.Id}  •  {siparis.Musteri.TamAd}  •  {siparis.ToplamTutar:N2} ₺"));
        }

        SeciliSiparis = FaturalanabilirSiparisler.FirstOrDefault();
    }

    private void SelectById(int id)
    {
        _suppressSelectionSync = true;
        SelectedFatura = Faturalar.FirstOrDefault(x => x.Id == id);
        _suppressSelectionSync = false;
        if (SelectedFatura is not null)
        {
            _ = ShowDetayAsync(id);
        }

        NotifySelectionCommands();
    }

    private void NotifySelectionCommands()
    {
        SilCommand.NotifyCanExecuteChanged();
        PdfAktarCommand.NotifyCanExecuteChanged();
        OdemeGuncelleCommand.NotifyCanExecuteChanged();
    }
}
