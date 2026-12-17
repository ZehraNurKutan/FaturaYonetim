using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IUrunService
{
    Task<IReadOnlyList<Urun>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Urun>> SearchAsync(string? term, CancellationToken cancellationToken = default);
    Task<Urun?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Urun> AddAsync(Urun urun, CancellationToken cancellationToken = default);
    Task UpdateAsync(Urun urun, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasSufficientStockAsync(int urunId, decimal miktar, CancellationToken cancellationToken = default);
    Task<bool> HasSiparisKalemiAsync(int id, CancellationToken cancellationToken = default);
}
