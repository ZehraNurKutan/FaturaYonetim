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
        Dogrula(urun);
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.Urunler.Add(urun);
        await db.SaveChangesAsync(cancellationToken);
        return urun;
    }

    public async Task UpdateAsync(Urun urun, CancellationToken cancellationToken = default)
    {
        Dogrula(urun);
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Urunler.FirstOrDefaultAsync(x => x.Id == urun.Id, cancellationToken)
            ?? throw new InvalidOperationException("Ürün bulunamadı.");

        entity.UrunAdi = urun.UrunAdi;
        entity.Birim = urun.Birim;
        entity.BirimFiyat = urun.BirimFiyat;
        entity.KDVOrani = urun.KDVOrani;
        entity.StokMiktari = urun.StokMiktari;
        entity.KritikStokSeviyesi = urun.KritikStokSeviyesi;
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

        if (await db.SiparisKalemleri.AnyAsync(x => x.UrunId == id, cancellationToken))
        {
            throw new InvalidOperationException("Bu ürün siparişlerde kullanılmış. Siparişte geçen ürün silinemez.");
        }

        db.Urunler.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Dogrula(Urun urun)
    {
        urun.UrunAdi = urun.UrunAdi?.Trim() ?? string.Empty;
        urun.Birim = string.IsNullOrWhiteSpace(urun.Birim) ? "Adet" : urun.Birim.Trim();

        if (urun.UrunAdi.Length == 0)
        {
            throw new InvalidOperationException("Ürün adı zorunludur.");
        }

        if (urun.BirimFiyat < 0)
        {
            throw new InvalidOperationException("Birim fiyat negatif olamaz.");
        }

        if (urun.StokMiktari < 0 || urun.KritikStokSeviyesi < 0)
        {
            throw new InvalidOperationException("Stok ve kritik seviye negatif olamaz.");
        }

        if (urun.KDVOrani < 0 || urun.KDVOrani > 100)
        {
            throw new InvalidOperationException("KDV oranı 0 ile 100 arasında olmalıdır.");
        }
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
