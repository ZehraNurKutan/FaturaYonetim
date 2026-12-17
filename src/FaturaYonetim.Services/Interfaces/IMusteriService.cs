using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IMusteriService
{
    Task<IReadOnlyList<Musteri>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Musteri>> SearchAsync(string? term, CancellationToken cancellationToken = default);
    Task<Musteri?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Musteri> AddAsync(Musteri musteri, CancellationToken cancellationToken = default);
    Task UpdateAsync(Musteri musteri, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasSiparisAsync(int id, CancellationToken cancellationToken = default);
}
