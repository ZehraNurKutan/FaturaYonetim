using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IFaturaService
{
    Task<IReadOnlyList<Fatura>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Fatura>> SearchAsync(string? term, OdemeDurumu? odemeDurumu, CancellationToken cancellationToken = default);
    Task<Fatura?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Fatura?> GetBySiparisIdAsync(int siparisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Siparis>> GetFaturalanabilirSiparislerAsync(CancellationToken cancellationToken = default);
    Task<Fatura> CreateFromSiparisAsync(int siparisId, CancellationToken cancellationToken = default);
    Task UpdateOdemeDurumuAsync(int id, OdemeDurumu durum, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<string> GenerateNextFaturaNoAsync(CancellationToken cancellationToken = default);
}
