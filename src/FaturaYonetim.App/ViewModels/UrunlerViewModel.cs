using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public partial class UrunlerViewModel : ObservableObject
{
    private static readonly string[] VarsayilanBirimler = ["Adet", "Kg", "Lt", "Paket", "Kutu", "Metre"];
    private static readonly decimal[] VarsayilanKdv = [0, 1, 10, 20];

    private readonly IUrunService _urunService;
    private readonly IDialogService _dialogService;
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionSync;

    public ObservableCollection<Urun> Urunler { get; } = new();
    public IReadOnlyList<string> Birimler { get; } = VarsayilanBirimler;
    public IReadOnlyList<decimal> KdvOranlari { get; } = VarsayilanKdv;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _sadeceKritikStok;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SilCommand))]
    private Urun? _selectedUrun;

    [ObservableProperty]
    private int _editingId;

    [ObservableProperty]
    private string _formUrunAdi = string.Empty;

    [ObservableProperty]
    private string _formBirim = "Adet";

    [ObservableProperty]
    private string _formBirimFiyat = string.Empty;

    [ObservableProperty]
    private decimal _formKdvOrani = 20m;

    [ObservableProperty]
    private string _formStokMiktari = string.Empty;

    [ObservableProperty]
    private string _formKritikStok = "5";

    [ObservableProperty]
    private string? _validationMessage;

    [ObservableProperty]
    private bool _isBusy;

    public string FormBaslik => EditingId == 0 ? "Yeni ürün" : "Ürünü düzenle";
    public string KaydetMetni => EditingId == 0 ? "Ekle" : "Güncelle";
    public int KayitSayisi => Urunler.Count;
    public int KritikSayisi => Urunler.Count(x => x.StokKritik);

    public UrunlerViewModel(IUrunService urunService, IDialogService dialogService)
    {
        _urunService = urunService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        await ReloadAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ReloadAsync();

    partial void OnSadeceKritikStokChanged(bool value) => _ = ReloadAsync();

    partial void OnSelectedUrunChanged(Urun? value)
    {
        if (_suppressSelectionSync || value is null)
        {
            return;
        }

        FillForm(value);
    }

    partial void OnEditingIdChanged(int value)
    {
        OnPropertyChanged(nameof(FormBaslik));
        OnPropertyChanged(nameof(KaydetMetni));
    }

    [RelayCommand]
    private void Yeni()
    {
        ClearForm();
        _suppressSelectionSync = true;
        SelectedUrun = null;
        _suppressSelectionSync = false;
    }

    [RelayCommand(CanExecute = nameof(CanKaydet))]
    private async Task KaydetAsync()
    {
        if (!TryValidate(out var error, out var fiyat, out var stok, out var kritik))
        {
            ValidationMessage = error;
            return;
        }

        ValidationMessage = null;
        IsBusy = true;

        try
        {
            if (EditingId == 0)
            {
                var urun = new Urun
                {
                    UrunAdi = FormUrunAdi.Trim(),
                    Birim = string.IsNullOrWhiteSpace(FormBirim) ? "Adet" : FormBirim.Trim(),
                    BirimFiyat = fiyat,
                    KDVOrani = FormKdvOrani,
                    StokMiktari = stok,
                    KritikStokSeviyesi = kritik
                };
                await _urunService.AddAsync(urun);
                _dialogService.Info("Ürün eklendi.", "Kayıt");
                await ReloadAsync();
                SelectById(urun.Id);
            }
            else
            {
                var mevcut = await _urunService.GetByIdAsync(EditingId);
                if (mevcut is null)
                {
                    _dialogService.Warn("Kayıt bulunamadı. Liste yenilendi.", "Kayıt");
                    await ReloadAsync();
                    return;
                }

                mevcut.UrunAdi = FormUrunAdi.Trim();
                mevcut.Birim = string.IsNullOrWhiteSpace(FormBirim) ? "Adet" : FormBirim.Trim();
                mevcut.BirimFiyat = fiyat;
                mevcut.KDVOrani = FormKdvOrani;
                mevcut.StokMiktari = stok;
                mevcut.KritikStokSeviyesi = kritik;
                await _urunService.UpdateAsync(mevcut);
                _dialogService.Info("Ürün güncellendi.", "Kayıt");
                await ReloadAsync();
                SelectById(mevcut.Id);
            }
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Kayıt hatası");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSil))]
    private async Task SilAsync()
    {
        if (SelectedUrun is null)
        {
            return;
        }

        if (!_dialogService.Confirm($"'{SelectedUrun.UrunAdi}' silinsin mi?\nBu işlem geri alınamaz.", "Silme onayı"))
        {
            return;
        }

        if (await _urunService.HasSiparisKalemiAsync(SelectedUrun.Id))
        {
            _dialogService.Warn("Bu ürün siparişlerde kullanılmış. Önce ilgili siparişler silinmeden ürün silinemez.", "Silinemez");
            return;
        }

        try
        {
            IsBusy = true;
            await _urunService.DeleteAsync(SelectedUrun.Id);
            ClearForm();
            await ReloadAsync();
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

    private bool CanKaydet() => !IsBusy;

    private bool CanSil() => SelectedUrun is not null && !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        KaydetCommand.NotifyCanExecuteChanged();
        SilCommand.NotifyCanExecuteChanged();
    }

    private async Task ReloadAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            IsBusy = true;
            var list = await _urunService.SearchAsync(SearchText, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            if (SadeceKritikStok)
            {
                list = list.Where(x => x.StokKritik).ToList();
            }

            Urunler.Clear();
            foreach (var urun in list)
            {
                Urunler.Add(urun);
            }

            OnPropertyChanged(nameof(KayitSayisi));
            OnPropertyChanged(nameof(KritikSayisi));
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            IsBusy = false;
            SilCommand.NotifyCanExecuteChanged();
        }
    }

    private void FillForm(Urun urun)
    {
        EditingId = urun.Id;
        FormUrunAdi = urun.UrunAdi;
        FormBirim = urun.Birim;
        FormBirimFiyat = FormatDecimal(urun.BirimFiyat);
        FormKdvOrani = urun.KDVOrani;
        FormStokMiktari = FormatDecimal(urun.StokMiktari);
        FormKritikStok = FormatDecimal(urun.KritikStokSeviyesi);
        ValidationMessage = null;
    }

    private void ClearForm()
    {
        EditingId = 0;
        FormUrunAdi = string.Empty;
        FormBirim = "Adet";
        FormBirimFiyat = string.Empty;
        FormKdvOrani = 20m;
        FormStokMiktari = string.Empty;
        FormKritikStok = "5";
        ValidationMessage = null;
    }

    private void SelectById(int id)
    {
        _suppressSelectionSync = true;
        SelectedUrun = Urunler.FirstOrDefault(x => x.Id == id);
        _suppressSelectionSync = false;
        if (SelectedUrun is not null)
        {
            FillForm(SelectedUrun);
        }
    }

    private bool TryValidate(out string? error, out decimal fiyat, out decimal stok, out decimal kritik)
    {
        fiyat = 0;
        stok = 0;
        kritik = 0;

        if (string.IsNullOrWhiteSpace(FormUrunAdi))
        {
            error = "Ürün adı zorunludur.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(FormBirim))
        {
            error = "Birim zorunludur.";
            return false;
        }

        if (!TryParseDecimal(FormBirimFiyat, out fiyat) || fiyat < 0)
        {
            error = "Birim fiyat 0 veya daha büyük bir sayı olmalıdır.";
            return false;
        }

        if (FormKdvOrani < 0 || FormKdvOrani > 100)
        {
            error = "KDV oranı 0-100 arasında olmalıdır.";
            return false;
        }

        if (!TryParseDecimal(FormStokMiktari, out stok) || stok < 0)
        {
            error = "Stok miktarı 0 veya daha büyük bir sayı olmalıdır.";
            return false;
        }

        if (!TryParseDecimal(FormKritikStok, out kritik) || kritik < 0)
        {
            error = "Kritik stok 0 veya daha büyük bir sayı olmalıdır.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool TryParseDecimal(string? text, out decimal value)
    {
        var normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static string FormatDecimal(decimal value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
