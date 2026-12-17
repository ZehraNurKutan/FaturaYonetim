using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Converters;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Implementations;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public sealed record RolSecenegi(KullaniciRol Deger, string Ad);

public partial class KullanicilarViewModel : ObservableObject
{
    private readonly IKullaniciService _kullaniciService;
    private readonly IDialogService _dialogService;
    private readonly UserSession _session;
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionSync;

    public ObservableCollection<Kullanici> Kullanicilar { get; } = new();

    public IReadOnlyList<RolSecenegi> RolSecenekleri { get; } =
        Enum.GetValues<KullaniciRol>()
            .Select(x => new RolSecenegi(x, KullaniciRolConverter.ToText(x)))
            .ToList();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SilCommand))]
    private Kullanici? _selectedKullanici;

    [ObservableProperty]
    private int _editingId;

    [ObservableProperty]
    private string _formKullaniciAdi = string.Empty;

    [ObservableProperty]
    private string _formAdSoyad = string.Empty;

    [ObservableProperty]
    private KullaniciRol _formRol = KullaniciRol.Kullanici;

    [ObservableProperty]
    private bool _formAktif = true;

    [ObservableProperty]
    private string _formMevcutSifre = string.Empty;

    [ObservableProperty]
    private string _formSifre = string.Empty;

    [ObservableProperty]
    private string _formSifreTekrar = string.Empty;

    [ObservableProperty]
    private string? _validationMessage;

    [ObservableProperty]
    private bool _isBusy;

    public bool IsAdmin => _session.Rol == KullaniciRol.Admin;
    public bool IsYeniKayit => EditingId == 0;
    public bool IsKendiHesabi => EditingId > 0 && EditingId == _session.Id;
    public bool GosterMevcutSifre => IsKendiHesabi;
    public bool GosterListeKomutlari => IsAdmin;
    public string FormBaslik => IsYeniKayit ? "Yeni kullanıcı" : IsKendiHesabi ? "Hesabım" : "Kullanıcıyı düzenle";
    public string KaydetMetni => IsYeniKayit ? "Ekle" : "Kaydet";
    public string SifreEtiketi => IsYeniKayit
        ? $"Şifre (en az {KullaniciService.MinSifreUzunlugu} karakter)"
        : "Yeni şifre (boş bırakılırsa değişmez)";
    public int KayitSayisi => Kullanicilar.Count;

    public event EventHandler? PasswordsCleared;

    public KullanicilarViewModel(
        IKullaniciService kullaniciService,
        IDialogService dialogService,
        UserSession session)
    {
        _kullaniciService = kullaniciService;
        _dialogService = dialogService;
        _session = session;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(GosterListeKomutlari));
        await ReloadAsync();
        if (!IsAdmin)
        {
            SelectById(_session.Id);
        }
    }

    partial void OnSearchTextChanged(string value) => _ = ReloadAsync();

    partial void OnSelectedKullaniciChanged(Kullanici? value)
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

    partial void OnEditingIdChanged(int value) => NotifyFormState();

    [RelayCommand]
    private void Yeni()
    {
        if (!IsAdmin)
        {
            return;
        }

        ClearForm();
        _suppressSelectionSync = true;
        SelectedKullanici = null;
        _suppressSelectionSync = false;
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
            if (IsYeniKayit)
            {
                var kayit = await _kullaniciService.CreateAsync(
                    FormKullaniciAdi,
                    FormSifre,
                    FormAdSoyad,
                    FormRol,
                    _session.Id);
                _dialogService.Info("Kullanıcı eklendi.", "Kayıt");
                await ReloadAsync();
                SelectById(kayit.Id);
            }
            else
            {
                var id = EditingId;
                if (!string.IsNullOrWhiteSpace(FormSifre))
                {
                    await _kullaniciService.ChangePasswordAsync(
                        id,
                        FormSifre,
                        IsKendiHesabi ? FormMevcutSifre : null,
                        _session.Id);
                }

                await _kullaniciService.UpdateAsync(
                    id,
                    FormKullaniciAdi,
                    FormAdSoyad,
                    FormRol,
                    FormAktif,
                    _session.Id);

                _dialogService.Info("Kullanıcı kaydedildi.", "Kayıt");
                await ReloadAsync();
                SelectById(id);

                if (id == _session.Id)
                {
                    var guncel = await _kullaniciService.GetByIdAsync(id);
                    if (guncel is not null)
                    {
                        _session.Refresh(guncel);
                    }
                }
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
        if (SelectedKullanici is null)
        {
            return;
        }

        if (!_dialogService.Confirm($"'{SelectedKullanici.KullaniciAdi}' silinsin mi?", "Silme onayı"))
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _kullaniciService.DeleteAsync(SelectedKullanici.Id, _session.Id);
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

    private bool CanSil() => IsAdmin && SelectedKullanici is not null && SelectedKullanici.Id != _session.Id && !IsBusy;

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
            var list = await _kullaniciService.SearchAsync(SearchText, _session.Id, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            Kullanicilar.Clear();
            foreach (var kullanici in list)
            {
                Kullanicilar.Add(kullanici);
            }

            OnPropertyChanged(nameof(KayitSayisi));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Kullanıcılar");
        }
        finally
        {
            IsBusy = false;
            SilCommand.NotifyCanExecuteChanged();
        }
    }

    private void FillForm(Kullanici kullanici)
    {
        EditingId = kullanici.Id;
        FormKullaniciAdi = kullanici.KullaniciAdi;
        FormAdSoyad = kullanici.AdSoyad;
        FormRol = kullanici.Rol;
        FormAktif = kullanici.Aktif;
        ClearPasswords();
        ValidationMessage = null;
    }

    private void ClearForm()
    {
        EditingId = 0;
        FormKullaniciAdi = string.Empty;
        FormAdSoyad = string.Empty;
        FormRol = KullaniciRol.Kullanici;
        FormAktif = true;
        ClearPasswords();
        ValidationMessage = null;
        NotifyFormState();
    }

    private void ClearPasswords()
    {
        FormMevcutSifre = string.Empty;
        FormSifre = string.Empty;
        FormSifreTekrar = string.Empty;
        PasswordsCleared?.Invoke(this, EventArgs.Empty);
    }

    private void SelectById(int id)
    {
        _suppressSelectionSync = true;
        SelectedKullanici = Kullanicilar.FirstOrDefault(x => x.Id == id);
        _suppressSelectionSync = false;
        if (SelectedKullanici is not null)
        {
            FillForm(SelectedKullanici);
        }
    }

    private void NotifyFormState()
    {
        OnPropertyChanged(nameof(IsYeniKayit));
        OnPropertyChanged(nameof(IsKendiHesabi));
        OnPropertyChanged(nameof(GosterMevcutSifre));
        OnPropertyChanged(nameof(FormBaslik));
        OnPropertyChanged(nameof(KaydetMetni));
        OnPropertyChanged(nameof(SifreEtiketi));
        SilCommand.NotifyCanExecuteChanged();
    }

    private bool TryValidate(out string? error)
    {
        if (string.IsNullOrWhiteSpace(FormKullaniciAdi))
        {
            error = "Kullanıcı adı zorunludur.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(FormAdSoyad))
        {
            error = "Ad soyad zorunludur.";
            return false;
        }

        if (IsYeniKayit && string.IsNullOrWhiteSpace(FormSifre))
        {
            error = "Yeni kullanıcı için şifre zorunludur.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(FormSifre) || !string.IsNullOrWhiteSpace(FormSifreTekrar))
        {
            if (FormSifre != FormSifreTekrar)
            {
                error = "Şifreler eşleşmiyor.";
                return false;
            }

            if (FormSifre.Length < KullaniciService.MinSifreUzunlugu)
            {
                error = $"Şifre en az {KullaniciService.MinSifreUzunlugu} karakter olmalıdır.";
                return false;
            }

            if (IsKendiHesabi && string.IsNullOrWhiteSpace(FormMevcutSifre))
            {
                error = "Şifre değiştirmek için mevcut şifreyi yazın.";
                return false;
            }
        }

        error = null;
        return true;
    }
}
