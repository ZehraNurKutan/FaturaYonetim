using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class SiparisService : ISiparisService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public SiparisService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<Siparis>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await SearchAsync(null, null, cancellationToken);
    }

    public async Task<IReadOnlyList<Siparis>> SearchAsync(string? term, SiparisDurumu? durum, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Siparisler
            .AsNoTracking()
            .Include(x => x.Musteri)
            .Include(x => x.Kalemler)
            .Include(x => x.Fatura)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(x =>
                x.Musteri.Ad.Contains(term) ||
                x.Musteri.SoyadUnvan.Contains(term) ||
                x.Id.ToString().Contains(term));
        }

        if (durum is not null)
        {
            query = query.Where(x => x.Durum == durum);
        }

        return await query
            .OrderByDescending(x => x.SiparisTarihi)
            .ToListAsync(cancellationToken);
    }

    public async Task<Siparis?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Siparisler
            .Include(x => x.Musteri)
            .Include(x => x.Kalemler)
                .ThenInclude(x => x.Urun)
            .Include(x => x.Fatura)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Siparis> CreateAsync(Siparis siparis, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        if (!await db.Musteriler.AnyAsync(x => x.Id == siparis.MusteriId, cancellationToken))
        {
            throw new InvalidOperationException("Müşteri bulunamadı.");
        }

        var kalemler = siparis.Kalemler.ToList();
        if (kalemler.Count == 0)
        {
            throw new InvalidOperationException("En az bir ürün satırı ekleyin.");
        }

        foreach (var grup in kalemler.GroupBy(x => x.UrunId))
        {
            var istenen = grup.Sum(x => x.Miktar);
            var urun = await db.Urunler.FirstOrDefaultAsync(x => x.Id == grup.Key, cancellationToken)
                ?? throw new InvalidOperationException("Ürün bulunamadı.");

            if (urun.StokMiktari < istenen)
            {
                throw new InvalidOperationException($"Yetersiz stok: {urun.UrunAdi}. Mevcut {urun.StokMiktari:0.##} {urun.Birim}.");
            }

            urun.StokMiktari -= istenen;
        }

        var kayit = new Siparis
        {
            MusteriId = siparis.MusteriId,
            SiparisTarihi = DateTime.Now,
            TeslimTarihi = siparis.TeslimTarihi,
            Durum = SiparisDurumu.Beklemede,
            Kalemler = kalemler.Select(k => new SiparisKalemi
            {
                UrunId = k.UrunId,
                Miktar = k.Miktar,
                BirimFiyat = k.BirimFiyat,
                AraToplam = Math.Round(k.Miktar * k.BirimFiyat, 2)
            }).ToList()
        };
        kayit.ToplamTutar = kayit.Kalemler.Sum(x => x.AraToplam);

        db.Siparisler.Add(kayit);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return kayit;
    }

    public async Task UpdateDurumAsync(int id, SiparisDurumu durum, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        var siparis = await db.Siparisler
            .Include(x => x.Kalemler)
            .Include(x => x.Fatura)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Sipariş bulunamadı.");

        if (siparis.Durum == durum)
        {
            return;
        }

        if (siparis.Fatura is not null && durum == SiparisDurumu.Iptal)
        {
            throw new InvalidOperationException("Faturalı sipariş iptal edilemez.");
        }

        if (siparis.Durum != SiparisDurumu.Iptal && durum == SiparisDurumu.Iptal)
        {
            await AdjustStockAsync(db, siparis.Kalemler, +1, cancellationToken);
        }
        else if (siparis.Durum == SiparisDurumu.Iptal && durum != SiparisDurumu.Iptal)
        {
            await AdjustStockAsync(db, siparis.Kalemler, -1, cancellationToken);
        }

        siparis.Durum = durum;
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        var siparis = await db.Siparisler
            .Include(x => x.Kalemler)
            .Include(x => x.Fatura)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (siparis is null)
        {
            return;
        }

        if (siparis.Fatura is not null)
        {
            throw new InvalidOperationException("Bu siparişin faturası var. Önce fatura silinmeden sipariş silinemez.");
        }

        if (siparis.Durum != SiparisDurumu.Iptal)
        {
            await AdjustStockAsync(db, siparis.Kalemler, +1, cancellationToken);
        }

        db.Siparisler.Remove(siparis);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task<bool> HasFaturaAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Faturalar.AnyAsync(x => x.SiparisId == id, cancellationToken);
    }

    private static async Task AdjustStockAsync(
        AppDbContext db,
        IEnumerable<SiparisKalemi> kalemler,
        int sign,
        CancellationToken cancellationToken)
    {
        foreach (var grup in kalemler.GroupBy(x => x.UrunId))
        {
            var urun = await db.Urunler.FirstOrDefaultAsync(x => x.Id == grup.Key, cancellationToken)
                ?? throw new InvalidOperationException("Ürün bulunamadı.");
            var delta = grup.Sum(x => x.Miktar) * sign;
            if (sign < 0 && urun.StokMiktari < Math.Abs(delta))
            {
                throw new InvalidOperationException($"Yetersiz stok: {urun.UrunAdi}.");
            }

            urun.StokMiktari += delta;
        }
    }
}
