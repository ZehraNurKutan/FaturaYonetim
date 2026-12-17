using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;

namespace FaturaYonetim.Services.Implementations;

public class GeceYedekService : IGeceYedekService
{
    private const int SaklananAdet = 30;
    private static readonly SemaphoreSlim Kapi = new(1, 1);

    private readonly IYedekService _yedek;
    private readonly IOtomasyonAyarService _ayar;
    private readonly IOtomasyonGunluk _gunluk;

    public GeceYedekService(IYedekService yedek, IOtomasyonAyarService ayar, IOtomasyonGunluk gunluk)
    {
        _yedek = yedek;
        _ayar = ayar;
        _gunluk = gunluk;
    }

    public async Task<string?> PlanliYedekAsync(CancellationToken cancellationToken = default)
    {
        var ayar = _ayar.Yukle();
        if (!ayar.GeceYedekAcik)
        {
            return null;
        }

        var simdi = DateTime.Now;
        var plan = new TimeSpan(ayar.YedekSaat, ayar.YedekDakika, 0);
        if (simdi.TimeOfDay < plan)
        {
            return null;
        }

        var dosya = Path.Combine(Klasor(), $"fatura-otomatik-{simdi:yyyyMMdd}.db");
        if (File.Exists(dosya))
        {
            return null;
        }

        await Kapi.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(dosya))
            {
                return null;
            }

            await _yedek.YedekAlAsync(dosya, cancellationToken);
            TemizleEskiler();
            await _gunluk.EkleAsync("Yedek", "Gece yedeği alındı: " + dosya, cancellationToken);
            return dosya;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _gunluk.EkleAsync("Yedek", "Gece yedeği alınamadı: " + ex.Message, cancellationToken);
            return null;
        }
        finally
        {
            Kapi.Release();
        }
    }

    public async Task<string> SimdiYedekAsync(CancellationToken cancellationToken = default)
    {
        await Kapi.WaitAsync(cancellationToken);
        try
        {
            var dosya = Path.Combine(Klasor(), $"fatura-otomatik-{DateTime.Now:yyyyMMdd-HHmmss}.db");
            await _yedek.YedekAlAsync(dosya, cancellationToken);
            TemizleEskiler();
            await _gunluk.EkleAsync("Yedek", "Elle yedek alındı: " + dosya, cancellationToken);
            return dosya;
        }
        finally
        {
            Kapi.Release();
        }
    }

    public string SonYedekMetni()
    {
        var klasor = Klasor();
        if (!Directory.Exists(klasor))
        {
            return "Henüz otomatik yedek yok";
        }

        var son = Directory.GetFiles(klasor, "fatura-otomatik-*.db")
            .Select(yol => new FileInfo(yol))
            .OrderByDescending(dosya => dosya.LastWriteTime)
            .FirstOrDefault();

        if (son is null)
        {
            return "Henüz otomatik yedek yok";
        }

        return son.LastWriteTime.ToString("dd.MM.yyyy HH:mm") + " — " + son.Name;
    }

    private static string Klasor()
    {
        var klasor = Path.Combine(DatabasePaths.GetFolder(), "otomatik-yedek");
        Directory.CreateDirectory(klasor);
        return klasor;
    }

    private static void TemizleEskiler()
    {
        var eskiler = Directory.GetFiles(Klasor(), "fatura-otomatik-*.db")
            .Select(yol => new FileInfo(yol))
            .OrderByDescending(dosya => dosya.LastWriteTime)
            .Skip(SaklananAdet)
            .ToList();

        foreach (var dosya in eskiler)
        {
            dosya.Delete();
        }
    }
}
