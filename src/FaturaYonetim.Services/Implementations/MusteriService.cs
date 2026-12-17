using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class MusteriService : IMusteriService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public MusteriService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<Musteri>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Musteriler
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.SoyadUnvan)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Musteri>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Musteriler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(x =>
                x.Ad.Contains(term) ||
                x.SoyadUnvan.Contains(term) ||
                (x.TelNo != null && x.TelNo.Contains(term)) ||
                (x.Email != null && x.Email.Contains(term)) ||
                (x.VergiNo != null && x.VergiNo.Contains(term)));
        }

        return await query
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.SoyadUnvan)
            .ToListAsync(cancellationToken);
    }

    public async Task<Musteri?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Musteriler.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Musteri> AddAsync(Musteri musteri, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        musteri.OlusturmaTarihi = DateTime.Now;
        db.Musteriler.Add(musteri);
        await db.SaveChangesAsync(cancellationToken);
        return musteri;
    }

    public async Task UpdateAsync(Musteri musteri, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.Musteriler.Update(musteri);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Musteriler.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return;
        }

        db.Musteriler.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasSiparisAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Siparisler.AnyAsync(x => x.MusteriId == id, cancellationToken);
    }
}
