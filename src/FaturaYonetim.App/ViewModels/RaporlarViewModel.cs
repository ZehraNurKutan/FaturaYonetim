using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaturaYonetim.App.Services;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FaturaYonetim.App.ViewModels;

public sealed record DonemSecenegi(string Kod, string Ad);

public partial class RaporlarViewModel : ObservableObject
{
    private static readonly SKColor Brand = new(0x1A, 0x5A, 0x68);
    private static readonly SKColor Muted = new(0x7A, 0x75, 0x6C);
    private static readonly SKColor GridLine = new(0xD4, 0xD0, 0xC8);

    private readonly IRaporService _raporService;
    private readonly IDialogService _dialogService;
    private bool _suppressDateReload;

    public IReadOnlyList<DonemSecenegi> Donemler { get; } =
    [
        new("7g", "Son 7 gün"),
        new("ay", "Bu ay"),
        new("gecen", "Geçen ay"),
        new("yil", "Bu yıl")
    ];

    public ObservableCollection<UrunSatisSatiri> EnCokSatanlar { get; } = new();
    public ObservableCollection<MusteriCiroSatiri> MusteriCiro { get; } = new();

    [ObservableProperty]
    private DonemSecenegi _seciliDonem;

    [ObservableProperty]
    private DateTime _baslangic;

    [ObservableProperty]
    private DateTime _bitis;

    [ObservableProperty]
    private int _siparisAdedi;

    [ObservableProperty]
    private decimal _siparisCiro;

    [ObservableProperty]
    private int _faturaAdedi;

    [ObservableProperty]
    private decimal _faturaCiro;

    [ObservableProperty]
    private decimal _tahsilEdilen;

    [ObservableProperty]
    private decimal _bekleyenTahsilat;

    [ObservableProperty]
    private ISeries[] _series = [];

    [ObservableProperty]
    private Axis[] _xAxes = [new Axis()];

    [ObservableProperty]
    private Axis[] _yAxes = [new Axis { MinLimit = 0 }];

    [ObservableProperty]
    private bool _hasGrafik;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasUrunSatis => EnCokSatanlar.Count > 0;
    public bool HasMusteriCiro => MusteriCiro.Count > 0;

    public RaporlarViewModel(IRaporService raporService, IDialogService dialogService)
    {
        _raporService = raporService;
        _dialogService = dialogService;
        _seciliDonem = Donemler[1];
        (_baslangic, _bitis) = HesaplaDonem(_seciliDonem);
        ApplyEmptyChart();
    }

    partial void OnSeciliDonemChanged(DonemSecenegi value)
    {
        _suppressDateReload = true;
        var (baslangic, bitis) = HesaplaDonem(value);
        Baslangic = baslangic;
        Bitis = bitis;
        _suppressDateReload = false;
        _ = LoadAsync();
    }

    partial void OnBaslangicChanged(DateTime value)
    {
        if (!_suppressDateReload)
        {
            _ = LoadAsync();
        }
    }

    partial void OnBitisChanged(DateTime value)
    {
        if (!_suppressDateReload)
        {
            _ = LoadAsync();
        }
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var rapor = await _raporService.GetSatisRaporuAsync(Baslangic, Bitis);

            SiparisAdedi = rapor.SiparisAdedi;
            SiparisCiro = rapor.SiparisCiro;
            FaturaAdedi = rapor.FaturaAdedi;
            FaturaCiro = rapor.FaturaCiro;
            TahsilEdilen = rapor.TahsilEdilen;
            BekleyenTahsilat = rapor.BekleyenTahsilat;

            Replace(EnCokSatanlar, rapor.EnCokSatanlar);
            Replace(MusteriCiro, rapor.MusteriCiro);
            ApplyChart(rapor);

            OnPropertyChanged(nameof(HasUrunSatis));
            OnPropertyChanged(nameof(HasMusteriCiro));
        }
        catch (Exception ex)
        {
            _dialogService.Error(ex.Message, "Raporlar");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyChart(SatisRaporu rapor)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var labels = rapor.CiroSerisi
            .Select(x => rapor.AylikGrup
                ? x.Tarih.ToString("MMM yyyy", tr)
                : x.Tarih.ToString("dd.MM", tr))
            .ToArray();
        var values = rapor.CiroSerisi.Select(x => (double)x.Tutar).ToArray();

        HasGrafik = rapor.CiroSerisi.Any(x => x.Tutar > 0 || x.Adet > 0);

        Series =
        [
            new ColumnSeries<double>
            {
                Values = values.Length == 0 ? [0] : values,
                Name = "Sipariş ciro",
                Fill = new SolidColorPaint(Brand),
                Stroke = null,
                MaxBarWidth = 28,
                Rx = 4,
                Ry = 4
            }
        ];

        XAxes =
        [
            new Axis
            {
                Labels = labels.Length == 0 ? [""] : labels,
                LabelsRotation = labels.Length > 12 ? 40 : 0,
                LabelsPaint = new SolidColorPaint(Muted),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColors.Transparent)
            }
        ];

        YAxes =
        [
            new Axis
            {
                MinLimit = 0,
                Labeler = value => value.ToString("N0", tr),
                LabelsPaint = new SolidColorPaint(Muted),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(GridLine) { StrokeThickness = 1 }
            }
        ];
    }

    private void ApplyEmptyChart()
    {
        HasGrafik = false;
        Series = [];
        XAxes = [new Axis { LabelsPaint = new SolidColorPaint(Muted) }];
        YAxes = [new Axis { MinLimit = 0, LabelsPaint = new SolidColorPaint(Muted) }];
    }

    private static (DateTime Baslangic, DateTime Bitis) HesaplaDonem(DonemSecenegi donem)
    {
        var bugun = DateTime.Today;
        return donem.Kod switch
        {
            "7g" => (bugun.AddDays(-6), bugun),
            "gecen" => (
                new DateTime(bugun.Year, bugun.Month, 1).AddMonths(-1),
                new DateTime(bugun.Year, bugun.Month, 1).AddDays(-1)),
            "yil" => (new DateTime(bugun.Year, 1, 1), bugun),
            _ => (new DateTime(bugun.Year, bugun.Month, 1), bugun)
        };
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
