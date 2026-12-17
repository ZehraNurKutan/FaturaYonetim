using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class UrunService : IUrunService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public UrunService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<Urun>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Urunler
            .AsNoTracking()
            .OrderBy(x => x.UrunAdi)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Urun>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Urunler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(x => x.UrunAdi.Contains(term) || x.Birim.Contains(term));
        }

        return await query.OrderBy(x => x.UrunAdi).ToListAsync(cancellationToken);
    }

    public async Task<Urun?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Urunler.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Urun> AddAsync(Urun urun, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.Urunler.Add(urun);
        await db.SaveChangesAsync(cancellationToken);
        return urun;
    }

    public async Task UpdateAsync(Urun urun, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.Urunler.Update(urun);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Urunler.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return;
        }

        db.Urunler.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasSufficientStockAsync(int urunId, decimal miktar, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var stok = await db.Urunler
            .AsNoTracking()
            .Where(x => x.Id == urunId)
            .Select(x => x.StokMiktari)
            .FirstOrDefaultAsync(cancellationToken);

        return stok >= miktar;
    }

    public async Task<bool> HasSiparisKalemiAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.SiparisKalemleri.AnyAsync(x => x.UrunId == id, cancellationToken);
    }
}
