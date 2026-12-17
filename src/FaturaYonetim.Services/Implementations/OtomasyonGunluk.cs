using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class OtomasyonGunluk : IOtomasyonGunluk
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public OtomasyonGunluk(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task EkleAsync(string tur, string mesaj, CancellationToken cancellationToken = default)
    {
        if (tur.Length > 20)
        {
            tur = tur[..20];
        }

        if (mesaj.Length > 500)
        {
            mesaj = mesaj[..500];
        }

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.OtomasyonKayitlari.Add(new OtomasyonKaydi
        {
            Tarih = DateTime.Now,
            Tur = tur,
            Mesaj = mesaj
        });
        await db.SaveChangesAsync(cancellationToken);

        var fazla = await db.OtomasyonKayitlari
            .OrderByDescending(x => x.Id)
            .Skip(80)
            .ToListAsync(cancellationToken);
        if (fazla.Count == 0)
        {
            return;
        }

        db.OtomasyonKayitlari.RemoveRange(fazla);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OtomasyonKaydi>> SonAsync(int adet = 40, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.OtomasyonKayitlari
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(adet)
            .ToListAsync(cancellationToken);
    }
}
