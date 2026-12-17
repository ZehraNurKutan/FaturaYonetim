using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IStokOtomasyonService
{
    Task<int> KontrolEtAsync(bool ayarGormezdenGel = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TedarikSiparis>> ListeAsync(CancellationToken cancellationToken = default);
    Task TeslimAlAsync(int id, CancellationToken cancellationToken = default);
    Task IptalAsync(int id, CancellationToken cancellationToken = default);
}
