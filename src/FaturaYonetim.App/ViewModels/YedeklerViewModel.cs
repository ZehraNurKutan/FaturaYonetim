using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.App.ViewModels;

public partial class YedeklerViewModel : ObservableObject
{
    private readonly IYedekService _yedekService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IDialogService _dialogService;
    private readonly IAppRestarter _appRestarter;
    private readonly UserSession _session;

    [ObservableProperty]
    private string _veritabaniYolu = string.Empty;

    [ObservableProperty]
    private string _boyutMetni = "-";

    [ObservableProperty]
    private string _sonDegisiklikMetni = "-";

    [ObservableProperty]
    private string? _sonIslemMesaji;

    [ObservableProperty]
    private bool _isBusy;

    public bool IsAdmin => _session.Rol == KullaniciRol.Admin;

    public YedeklerViewModel(
        IYedekService yedekService,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        IAppRestarter appRestarter,
        UserSession session)
    {
        _yedekService = yedekService;
        _fileDialogService = fileDialogService;
        _dialogService = dialogService;
        _appRestarter = appRestarter;
        _session = session;
    }

    [RelayCommand]
    public void Load()
    {
        OnPropertyChanged(nameof(IsAdmin));
        var bilgi = _yedekService.GetBilgi();
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        VeritabaniYolu = bilgi.Yol;
        BoyutMetni = bilgi.DosyaVar ? FormatSize(bilgi.Boyut) : "Dosya yok";
        SonDegisiklikMetni = bilgi.SonDegisiklik?.ToString("dd.MM.yyyy HH:mm", tr) ?? "-";
    }

    [RelayCommand(CanExecute = nameof(CanCalis))]
    private async Task YedekAlAsync()
    {
        var ad = $"FaturaYedek-{DateTime.Now:yyyy-MM-dd-HHmm}.db";
        var path = _fileDialogService.SaveFile(
            "Veritabanı yedeği kaydet",
            "Yedek dosyası|*.db",
            ad);
        if (path is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _yedekService.YedekAlAsync(path);
            SonIslemMesaji = $"Yedek kaydedildi: {path}";
            if (_dialogService.Confirm("Yedek alındı. Klasör açılsın mı?", "Yedek"))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Yedek hatası");
        }
        finally
        {
            IsBusy = false;
            Load();
        }
    }

    [RelayCommand(CanExecute = nameof(CanCalis))]
    private async Task GeriYukleAsync()
    {
        if (!IsAdmin)
        {
            _dialogService.Warn("Geri yükleme yalnızca yönetici içindir.", "Yedek");
            return;
        }

        if (!_dialogService.Confirm(
                "Seçilen yedek mevcut verilerin üzerine yazılır.\nBu işlem geri alınamaz. Devam edilsin mi?",
                "Geri yükleme onayı"))
        {
            return;
        }

        var path = _fileDialogService.OpenFile(
            "Yedek dosyası seç",
            "Yedek dosyası|*.db|Tüm dosyalar|*.*");
        if (path is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var safety = await _yedekService.GeriYukleAsync(path);
            _appRestarter.RestartOrExit(
                $"Yedek geri yüklendi.\nÖnceki veri şuraya kopyalandı:\n{safety}");
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Geri yükleme hatası");
            IsBusy = false;
            Load();
        }
    }

    private bool CanCalis() => !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        YedekAlCommand.NotifyCanExecuteChanged();
        GeriYukleCommand.NotifyCanExecuteChanged();
    }

    private static string FormatSize(long bytes)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        var kb = bytes / 1024d;
        return kb < 1024
            ? kb.ToString("N1", tr) + " KB"
            : (kb / 1024d).ToString("N1", tr) + " MB";
    }
}
