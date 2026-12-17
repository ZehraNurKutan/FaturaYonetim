using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class FaturaService : IFaturaService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public FaturaService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public Task<IReadOnlyList<Fatura>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return SearchAsync(null, null, cancellationToken);
    }

    public async Task<IReadOnlyList<Fatura>> SearchAsync(string? term, OdemeDurumu? odemeDurumu, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Faturalar
            .AsNoTracking()
            .Include(x => x.Siparis)
                .ThenInclude(x => x.Musteri)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(x =>
                x.FaturaNo.Contains(term) ||
                x.Siparis.Musteri.Ad.Contains(term) ||
                x.Siparis.Musteri.SoyadUnvan.Contains(term));
        }

        if (odemeDurumu is not null)
        {
            query = query.Where(x => x.OdemeDurumu == odemeDurumu);
        }

        return await query
            .OrderByDescending(x => x.FaturaTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<Fatura?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Faturalar
            .Include(x => x.Siparis)
                .ThenInclude(x => x.Musteri)
            .Include(x => x.Siparis)
                .ThenInclude(x => x.Kalemler)
                    .ThenInclude(x => x.Urun)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Fatura?> GetBySiparisIdAsync(int siparisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Faturalar.FirstOrDefaultAsync(x => x.SiparisId == siparisId, cancellationToken);
    }

    public async Task<IReadOnlyList<Siparis>> GetFaturalanabilirSiparislerAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Siparisler
            .AsNoTracking()
            .Include(x => x.Musteri)
            .Include(x => x.Kalemler)
            .Where(x => x.Fatura == null && x.Durum != SiparisDurumu.Iptal)
            .OrderByDescending(x => x.SiparisTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<Fatura> CreateFromSiparisAsync(int siparisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        if (await db.Faturalar.AnyAsync(x => x.SiparisId == siparisId, cancellationToken))
        {
            throw new InvalidOperationException("Bu sipariş için zaten fatura oluşturulmuş.");
        }

        var siparis = await db.Siparisler
            .Include(x => x.Kalemler)
                .ThenInclude(x => x.Urun)
            .FirstOrDefaultAsync(x => x.Id == siparisId, cancellationToken)
            ?? throw new InvalidOperationException("Sipariş bulunamadı.");

        if (siparis.Durum == SiparisDurumu.Iptal)
        {
            throw new InvalidOperationException("İptal edilmiş sipariş faturalanamaz.");
        }

        if (siparis.Kalemler.Count == 0)
        {
            throw new InvalidOperationException("Siparişte faturalanacak kalem yok.");
        }

        decimal araToplam = 0;
        decimal kdv = 0;
        foreach (var kalem in siparis.Kalemler)
        {
            araToplam += kalem.AraToplam;
            var oran = kalem.Urun?.KDVOrani ?? 0;
            kdv += kalem.AraToplam * (oran / 100m);
        }

        var fatura = new Fatura
        {
            SiparisId = siparis.Id,
            FaturaNo = await GenerateNextFaturaNoAsync(db, cancellationToken),
            FaturaTarihi = DateTime.Now,
            ToplamTutar = Math.Round(araToplam, 2),
            KDVTutari = Math.Round(kdv, 2),
            GenelToplam = Math.Round(araToplam + kdv, 2),
            OdemeDurumu = OdemeDurumu.Bekliyor
        };

        db.Faturalar.Add(fatura);
        await db.SaveChangesAsync(cancellationToken);
        return fatura;
    }

    public async Task UpdateOdemeDurumuAsync(int id, OdemeDurumu durum, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var fatura = await db.Faturalar.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Fatura bulunamadı.");
        fatura.OdemeDurumu = durum;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var fatura = await db.Faturalar.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (fatura is null)
        {
            return;
        }

        db.Faturalar.Remove(fatura);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> GenerateNextFaturaNoAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await GenerateNextFaturaNoAsync(db, cancellationToken);
    }

    private static async Task<string> GenerateNextFaturaNoAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var year = DateTime.Now.Year;
        var prefix = $"FTR-{year}-";

        var lastNo = await db.Faturalar
            .AsNoTracking()
            .Where(x => x.FaturaNo.StartsWith(prefix))
            .Select(x => x.FaturaNo)
            .OrderByDescending(x => x)
            .FirstOrDefaultAsync(cancellationToken);

        var next = 1;
        if (lastNo is not null && lastNo.Length >= prefix.Length + 4
            && int.TryParse(lastNo[prefix.Length..], out var parsed))
        {
            next = parsed + 1;
        }

        return $"{prefix}{next:0000}";
    }
}
