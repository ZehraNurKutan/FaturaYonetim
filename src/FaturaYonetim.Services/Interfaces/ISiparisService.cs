using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface ISiparisService
{
    Task<IReadOnlyList<Siparis>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Siparis>> SearchAsync(string? term, SiparisDurumu? durum, CancellationToken cancellationToken = default);
    Task<Siparis?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Siparis> CreateAsync(Siparis siparis, CancellationToken cancellationToken = default);
    Task UpdateDurumAsync(int id, SiparisDurumu durum, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasFaturaAsync(int id, CancellationToken cancellationToken = default);
}
