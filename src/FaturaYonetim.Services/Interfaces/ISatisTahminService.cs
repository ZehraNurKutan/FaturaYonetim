using FaturaYonetim.Services.Dtos;

namespace FaturaYonetim.Services.Interfaces;

public interface ISatisTahminService
{
    Task<IReadOnlyList<TahminSatiri>> TahminEtAsync(CancellationToken cancellationToken = default);
}
