using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public partial class MusterilerViewModel : ObservableObject
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private readonly IMusteriService _musteriService;
    private readonly IDialogService _dialogService;
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionSync;

    public ObservableCollection<Musteri> Musteriler { get; } = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SilCommand))]
    private Musteri? _selectedMusteri;

    [ObservableProperty]
    private int _editingId;

    [ObservableProperty]
    private string _formAd = string.Empty;

    [ObservableProperty]
    private string _formSoyadUnvan = string.Empty;

    [ObservableProperty]
    private string _formTelNo = string.Empty;

    [ObservableProperty]
    private string _formEmail = string.Empty;

    [ObservableProperty]
    private string _formAdres = string.Empty;

    [ObservableProperty]
    private string _formVergiNo = string.Empty;

    [ObservableProperty]
    private string _formVergiDairesi = string.Empty;

    [ObservableProperty]
    private string? _validationMessage;

    [ObservableProperty]
    private bool _isBusy;

    public string FormBaslik => EditingId == 0 ? "Yeni müşteri" : "Müşteriyi düzenle";
    public string KaydetMetni => EditingId == 0 ? "Ekle" : "Güncelle";
    public int KayitSayisi => Musteriler.Count;

    public MusterilerViewModel(IMusteriService musteriService, IDialogService dialogService)
    {
        _musteriService = musteriService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        await ReloadAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        _ = ReloadAsync();
    }

    partial void OnSelectedMusteriChanged(Musteri? value)
    {
        if (_suppressSelectionSync)
        {
            return;
        }

        if (value is null)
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
        SelectedMusteri = null;
        _suppressSelectionSync = false;
        ValidationMessage = null;
    }

    [RelayCommand(CanExecute = nameof(CanKaydet))]
    private async Task KaydetAsync()
    {
        if (!TryValidate(out var error))
        {
            ValidationMessage = error;
            return;
        }

        ValidationMessage = null;
        IsBusy = true;

        try
        {
            var musteri = new Musteri
            {
                Id = EditingId,
                Ad = FormAd.Trim(),
                SoyadUnvan = FormSoyadUnvan.Trim(),
                TelNo = NormalizeOptional(FormTelNo),
                Email = NormalizeOptional(FormEmail),
                Adres = NormalizeOptional(FormAdres),
                VergiNo = NormalizeOptional(FormVergiNo),
                VergiDairesi = NormalizeOptional(FormVergiDairesi)
            };

            if (EditingId == 0)
            {
                await _musteriService.AddAsync(musteri);
                _dialogService.Info("Müşteri eklendi.", "Kayıt");
            }
            else
            {
                var mevcut = await _musteriService.GetByIdAsync(EditingId);
                if (mevcut is null)
                {
                    _dialogService.Warn("Kayıt bulunamadı. Liste yenilendi.", "Kayıt");
                    await ReloadAsync();
                    return;
                }

                mevcut.Ad = musteri.Ad;
                mevcut.SoyadUnvan = musteri.SoyadUnvan;
                mevcut.TelNo = musteri.TelNo;
                mevcut.Email = musteri.Email;
                mevcut.Adres = musteri.Adres;
                mevcut.VergiNo = musteri.VergiNo;
                mevcut.VergiDairesi = musteri.VergiDairesi;
                await _musteriService.UpdateAsync(mevcut);
                _dialogService.Info("Müşteri güncellendi.", "Kayıt");
            }

            var savedId = EditingId == 0 ? musteri.Id : EditingId;
            await ReloadAsync();
            SelectById(savedId);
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
        if (SelectedMusteri is null)
        {
            return;
        }

        var ad = SelectedMusteri.TamAd;
        if (!_dialogService.Confirm($"'{ad}' silinsin mi?\nBu işlem geri alınamaz.", "Silme onayı"))
        {
            return;
        }

        if (await _musteriService.HasSiparisAsync(SelectedMusteri.Id))
        {
            _dialogService.Warn("Bu müşteriye ait sipariş var. Önce siparişleri silmeden müşteri silinemez.", "Silinemez");
            return;
        }

        try
        {
            IsBusy = true;
            await _musteriService.DeleteAsync(SelectedMusteri.Id);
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

    private bool CanSil() => SelectedMusteri is not null && !IsBusy;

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
            var list = await _musteriService.SearchAsync(SearchText, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            Musteriler.Clear();
            foreach (var musteri in list)
            {
                Musteriler.Add(musteri);
            }

            OnPropertyChanged(nameof(KayitSayisi));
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

    private void FillForm(Musteri musteri)
    {
        EditingId = musteri.Id;
        FormAd = musteri.Ad;
        FormSoyadUnvan = musteri.SoyadUnvan;
        FormTelNo = musteri.TelNo ?? string.Empty;
        FormEmail = musteri.Email ?? string.Empty;
        FormAdres = musteri.Adres ?? string.Empty;
        FormVergiNo = musteri.VergiNo ?? string.Empty;
        FormVergiDairesi = musteri.VergiDairesi ?? string.Empty;
        ValidationMessage = null;
    }

    private void ClearForm()
    {
        EditingId = 0;
        FormAd = string.Empty;
        FormSoyadUnvan = string.Empty;
        FormTelNo = string.Empty;
        FormEmail = string.Empty;
        FormAdres = string.Empty;
        FormVergiNo = string.Empty;
        FormVergiDairesi = string.Empty;
        ValidationMessage = null;
    }

    private void SelectById(int id)
    {
        _suppressSelectionSync = true;
        SelectedMusteri = Musteriler.FirstOrDefault(x => x.Id == id);
        _suppressSelectionSync = false;
        if (SelectedMusteri is not null)
        {
            FillForm(SelectedMusteri);
        }
    }

    private bool TryValidate(out string? error)
    {
        if (string.IsNullOrWhiteSpace(FormAd))
        {
            error = "Ad zorunludur.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(FormSoyadUnvan))
        {
            error = "Soyad / Ünvan zorunludur.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(FormEmail) && !EmailRegex.IsMatch(FormEmail.Trim()))
        {
            error = "E-posta adresi geçersiz.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(FormTelNo))
        {
            var rakam = new string(FormTelNo.Where(char.IsDigit).ToArray());
            if (rakam.Length < 10)
            {
                error = "Telefon en az 10 rakam olmalıdır.";
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(FormVergiNo))
        {
            var vergi = FormVergiNo.Trim();
            if (!vergi.All(char.IsDigit))
            {
                error = "Vergi numarası yalnızca rakam içermelidir.";
                return false;
            }

            if (vergi.Length is not (10 or 11))
            {
                error = "Vergi numarası 10 veya 11 haneli olmalıdır.";
                return false;
            }
        }

        error = null;
        return true;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
