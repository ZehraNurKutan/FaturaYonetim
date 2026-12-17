using FaturaYonetim.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FaturaYonetim.App.Hosting;

public class OtomasyonWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private DateTime _sonStok = DateTime.MinValue;
    private DateTime _sonEposta = DateTime.MinValue;

    public OtomasyonWorker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var ayar = scope.ServiceProvider.GetRequiredService<IOtomasyonAyarService>().Yukle();
                var yedek = scope.ServiceProvider.GetRequiredService<IGeceYedekService>();
                await yedek.PlanliYedekAsync(stoppingToken);

                if (ayar.StokSiparisAcik && DateTime.Now - _sonStok >= TimeSpan.FromMinutes(1))
                {
                    var stok = scope.ServiceProvider.GetRequiredService<IStokOtomasyonService>();
                    await stok.KontrolEtAsync(cancellationToken: stoppingToken);
                    _sonStok = DateTime.Now;
                }

                var aralik = Math.Clamp(ayar.EpostaAralikDakika, 1, 240);
                if (ayar.EpostaFaturaAcik && DateTime.Now - _sonEposta >= TimeSpan.FromMinutes(aralik))
                {
                    var posta = scope.ServiceProvider.GetRequiredService<IEpostaFaturaService>();
                    await posta.KontrolEtAsync(stoppingToken);
                    _sonEposta = DateTime.Now;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                // Bir tur hata verirse sonraki turda yeniden dener.
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
