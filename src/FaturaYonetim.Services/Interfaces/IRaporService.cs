using FaturaYonetim.Services.Dtos;

namespace FaturaYonetim.Services.Interfaces;

public interface IRaporService
{
    Task<DashboardOzet> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<SatisRaporu> GetSatisRaporuAsync(DateTime baslangic, DateTime bitis, CancellationToken cancellationToken = default);
}
