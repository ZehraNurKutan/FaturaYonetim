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
        Dogrula(musteri);
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        musteri.OlusturmaTarihi = DateTime.Now;
        db.Musteriler.Add(musteri);
        await db.SaveChangesAsync(cancellationToken);
        return musteri;
    }

    public async Task UpdateAsync(Musteri musteri, CancellationToken cancellationToken = default)
    {
        Dogrula(musteri);
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Musteriler.FirstOrDefaultAsync(x => x.Id == musteri.Id, cancellationToken)
            ?? throw new InvalidOperationException("Müşteri bulunamadı.");

        entity.Ad = musteri.Ad;
        entity.SoyadUnvan = musteri.SoyadUnvan;
        entity.TelNo = musteri.TelNo;
        entity.Email = musteri.Email;
        entity.Adres = musteri.Adres;
        entity.VergiNo = musteri.VergiNo;
        entity.VergiDairesi = musteri.VergiDairesi;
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

        if (await db.Siparisler.AnyAsync(x => x.MusteriId == id, cancellationToken))
        {
            throw new InvalidOperationException("Bu müşterinin siparişi var. Siparişi olan müşteri silinemez.");
        }

        db.Musteriler.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Dogrula(Musteri musteri)
    {
        musteri.Ad = musteri.Ad?.Trim() ?? string.Empty;
        musteri.SoyadUnvan = musteri.SoyadUnvan?.Trim() ?? string.Empty;
        musteri.TelNo = BosIseNull(musteri.TelNo);
        musteri.Email = BosIseNull(musteri.Email);
        musteri.Adres = BosIseNull(musteri.Adres);
        musteri.VergiNo = BosIseNull(musteri.VergiNo);
        musteri.VergiDairesi = BosIseNull(musteri.VergiDairesi);

        if (musteri.Ad.Length == 0 || musteri.SoyadUnvan.Length == 0)
        {
            throw new InvalidOperationException("Ad ve soyad / ünvan zorunludur.");
        }

        if (musteri.Email is not null && !musteri.Email.Contains('@'))
        {
            throw new InvalidOperationException("E-posta adresi geçersiz.");
        }

        if (musteri.VergiNo is not null &&
            (musteri.VergiNo.Length is not (10 or 11) || musteri.VergiNo.Any(ch => !char.IsDigit(ch))))
        {
            throw new InvalidOperationException("Vergi numarası 10 veya 11 haneli olmalıdır.");
        }
    }

    private static string? BosIseNull(string? deger) =>
        string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();

    public async Task<bool> HasSiparisAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Siparisler.AnyAsync(x => x.MusteriId == id, cancellationToken);
    }
}
