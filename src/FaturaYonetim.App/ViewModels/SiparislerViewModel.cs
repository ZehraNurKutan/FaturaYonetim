using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Converters;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public sealed record DurumSecenegi(SiparisDurumu Deger, string Ad);

public sealed record DurumFiltreSecenegi(SiparisDurumu? Deger, string Ad);

public partial class SiparisKalemSatiri : ObservableObject
{
    public int UrunId { get; init; }
    public string UrunAdi { get; init; } = string.Empty;
    public string Birim { get; init; } = string.Empty;
    public decimal Miktar { get; init; }
    public decimal BirimFiyat { get; init; }
    public decimal AraToplam => Math.Round(Miktar * BirimFiyat, 2);
}

public partial class SiparislerViewModel : ObservableObject
{
    private readonly ISiparisService _siparisService;
    private readonly IMusteriService _musteriService;
    private readonly IUrunService _urunService;
    private readonly IDialogService _dialogService;
    private CancellationTokenSource? _searchCts;
    private bool _suppressSelectionSync;

    public ObservableCollection<Siparis> Siparisler { get; } = new();
    public ObservableCollection<Musteri> Musteriler { get; } = new();
    public ObservableCollection<Urun> Urunler { get; } = new();
    public ObservableCollection<SiparisKalemSatiri> Kalemler { get; } = new();
    public IReadOnlyList<DurumSecenegi> DurumSecenekleri { get; } =
        Enum.GetValues<SiparisDurumu>()
            .Select(x => new DurumSecenegi(x, SiparisDurumuConverter.ToText(x)))
            .ToList();

    public IReadOnlyList<DurumFiltreSecenegi> DurumFiltreleri { get; } =
        new[] { new DurumFiltreSecenegi(null, "Tüm durumlar") }
            .Concat(Enum.GetValues<SiparisDurumu>().Select(x => new DurumFiltreSecenegi(x, SiparisDurumuConverter.ToText(x))))
            .ToList();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private DurumFiltreSecenegi _seciliDurumFiltresi = new(null, "Tüm durumlar");

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SilCommand))]
    private Siparis? _selectedSiparis;

    [ObservableProperty]
    private int _editingId;

    [ObservableProperty]
    private Musteri? _formMusteri;

    [ObservableProperty]
    private DateTime? _formTeslimTarihi;

    [ObservableProperty]
    private SiparisDurumu _formDurum = SiparisDurumu.Beklemede;

    [ObservableProperty]
    private Urun? _seciliUrun;

    [ObservableProperty]
    private string _formMiktar = "1";

    [ObservableProperty]
    private string? _validationMessage;

    [ObservableProperty]
    private bool _isBusy;

    public bool IsYeni => EditingId == 0;
    public string FormBaslik => IsYeni ? "Yeni sipariş" : $"Sipariş #{EditingId}";
    public string KaydetMetni => IsYeni ? "Siparişi kaydet" : "Durumu güncelle";
    public int KayitSayisi => Siparisler.Count;
    public decimal ToplamTutar => Kalemler.Sum(x => x.AraToplam);
    public string ToplamMetni => ToplamTutar.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " ₺";

    public SiparislerViewModel(
        ISiparisService siparisService,
        IMusteriService musteriService,
        IUrunService urunService,
        IDialogService dialogService)
    {
        _siparisService = siparisService;
        _musteriService = musteriService;
        _urunService = urunService;
        _dialogService = dialogService;
        _seciliDurumFiltresi = DurumFiltreleri[0];
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        await LoadLookupsAsync();
        await ReloadAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ReloadAsync();

    partial void OnSeciliDurumFiltresiChanged(DurumFiltreSecenegi value) => _ = ReloadAsync();

    partial void OnSelectedSiparisChanged(Siparis? value)
    {
        if (_suppressSelectionSync || value is null)
        {
            return;
        }

        _ = ShowSiparisAsync(value.Id);
    }

    partial void OnEditingIdChanged(int value)
    {
        OnPropertyChanged(nameof(IsYeni));
        OnPropertyChanged(nameof(FormBaslik));
        OnPropertyChanged(nameof(KaydetMetni));
    }

    [RelayCommand]
    private void Yeni()
    {
        ClearForm();
        _suppressSelectionSync = true;
        SelectedSiparis = null;
        _suppressSelectionSync = false;
    }

    [RelayCommand]
    private void SatirEkle()
    {
        if (EditingId != 0)
        {
            ValidationMessage = "Kayıtlı siparişe satır eklenemez. Yeni sipariş oluşturun.";
            return;
        }

        if (SeciliUrun is null)
        {
            ValidationMessage = "Önce bir ürün seçin.";
            return;
        }

        if (!TryParseDecimal(FormMiktar, out var miktar) || miktar <= 0)
        {
            ValidationMessage = "Miktar 0'dan büyük bir sayı olmalıdır.";
            return;
        }

        var sepetteki = Kalemler.Where(x => x.UrunId == SeciliUrun.Id).Sum(x => x.Miktar);
        if (sepetteki + miktar > SeciliUrun.StokMiktari)
        {
            _dialogService.Warn(
                $"Stok yetersiz. {SeciliUrun.UrunAdi} için mevcut stok {SeciliUrun.StokMiktari:0.##} {SeciliUrun.Birim}.",
                "Stok uyarısı");
            ValidationMessage = "Stok yetersiz; satır eklenmedi.";
            return;
        }

        Kalemler.Add(new SiparisKalemSatiri
        {
            UrunId = SeciliUrun.Id,
            UrunAdi = SeciliUrun.UrunAdi,
            Birim = SeciliUrun.Birim,
            Miktar = miktar,
            BirimFiyat = SeciliUrun.BirimFiyat
        });

        FormMiktar = "1";
        ValidationMessage = null;
        NotifyTotals();
    }

    [RelayCommand]
    private void SatirSil(SiparisKalemSatiri? satir)
    {
        if (satir is null || EditingId != 0)
        {
            return;
        }

        Kalemler.Remove(satir);
        NotifyTotals();
    }

    [RelayCommand(CanExecute = nameof(CanKaydet))]
    private async Task KaydetAsync()
    {
        if (EditingId == 0)
        {
            await CreateAsync();
        }
        else
        {
            await UpdateDurumAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanSil))]
    private async Task SilAsync()
    {
        if (SelectedSiparis is null)
        {
            return;
        }

        if (!_dialogService.Confirm($"Sipariş #{SelectedSiparis.Id} silinsin mi?\nStoklar geri yazılır.", "Silme onayı"))
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _siparisService.DeleteAsync(SelectedSiparis.Id);
            ClearForm();
            await LoadLookupsAsync();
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

    private bool CanSil() => SelectedSiparis is not null && !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        KaydetCommand.NotifyCanExecuteChanged();
        SilCommand.NotifyCanExecuteChanged();
    }

    private async Task CreateAsync()
    {
        if (FormMusteri is null)
        {
            ValidationMessage = "Müşteri seçimi zorunludur.";
            return;
        }

        if (Kalemler.Count == 0)
        {
            ValidationMessage = "En az bir ürün satırı ekleyin.";
            return;
        }

        ValidationMessage = null;
        IsBusy = true;
        try
        {
            var siparis = new Siparis
            {
                MusteriId = FormMusteri.Id,
                TeslimTarihi = FormTeslimTarihi,
                Kalemler = Kalemler.Select(k => new SiparisKalemi
                {
                    UrunId = k.UrunId,
                    Miktar = k.Miktar,
                    BirimFiyat = k.BirimFiyat,
                    AraToplam = k.AraToplam
                }).ToList()
            };

            var kayit = await _siparisService.CreateAsync(siparis);
            _dialogService.Info($"Sipariş #{kayit.Id} kaydedildi. Toplam {kayit.ToplamTutar:N2} ₺", "Sipariş");
            await LoadLookupsAsync();
            await ReloadAsync();
            SelectById(kayit.Id);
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

    private async Task UpdateDurumAsync()
    {
        IsBusy = true;
        try
        {
            await _siparisService.UpdateDurumAsync(EditingId, FormDurum);
            _dialogService.Info($"Durum: {SiparisDurumuConverter.ToText(FormDurum)}", "Sipariş");
            await LoadLookupsAsync();
            await ReloadAsync();
            SelectById(EditingId);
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

    private async Task ShowSiparisAsync(int id)
    {
        var siparis = await _siparisService.GetByIdAsync(id);
        if (siparis is null)
        {
            return;
        }

        EditingId = siparis.Id;
        FormMusteri = Musteriler.FirstOrDefault(x => x.Id == siparis.MusteriId);
        FormTeslimTarihi = siparis.TeslimTarihi;
        FormDurum = siparis.Durum;
        Kalemler.Clear();
        foreach (var kalem in siparis.Kalemler)
        {
            Kalemler.Add(new SiparisKalemSatiri
            {
                UrunId = kalem.UrunId,
                UrunAdi = kalem.Urun?.UrunAdi ?? $"Ürün #{kalem.UrunId}",
                Birim = kalem.Urun?.Birim ?? string.Empty,
                Miktar = kalem.Miktar,
                BirimFiyat = kalem.BirimFiyat
            });
        }

        ValidationMessage = null;
        NotifyTotals();
    }

    private async Task LoadLookupsAsync()
    {
        var musteriler = await _musteriService.GetAllAsync();
        var urunler = await _urunService.GetAllAsync();

        Musteriler.Clear();
        foreach (var musteri in musteriler)
        {
            Musteriler.Add(musteri);
        }

        Urunler.Clear();
        foreach (var urun in urunler)
        {
            Urunler.Add(urun);
        }
    }

    private async Task ReloadAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            IsBusy = true;
            var list = await _siparisService.SearchAsync(SearchText, SeciliDurumFiltresi.Deger, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            Siparisler.Clear();
            foreach (var siparis in list)
            {
                Siparisler.Add(siparis);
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

    private void ClearForm()
    {
        EditingId = 0;
        FormMusteri = null;
        FormTeslimTarihi = null;
        FormDurum = SiparisDurumu.Beklemede;
        SeciliUrun = null;
        FormMiktar = "1";
        Kalemler.Clear();
        ValidationMessage = null;
        NotifyTotals();
    }

    private void SelectById(int id)
    {
        _suppressSelectionSync = true;
        SelectedSiparis = Siparisler.FirstOrDefault(x => x.Id == id);
        _suppressSelectionSync = false;
        if (SelectedSiparis is not null)
        {
            _ = ShowSiparisAsync(id);
        }
    }

    private void NotifyTotals()
    {
        OnPropertyChanged(nameof(ToplamTutar));
        OnPropertyChanged(nameof(ToplamMetni));
    }

    private static bool TryParseDecimal(string? text, out decimal value)
    {
        var normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
