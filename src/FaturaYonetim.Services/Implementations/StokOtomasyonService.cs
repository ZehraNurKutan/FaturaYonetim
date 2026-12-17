using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class StokOtomasyonService : IStokOtomasyonService
{
    private static readonly SemaphoreSlim Kapi = new(1, 1);

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly IOtomasyonAyarService _ayar;
    private readonly IOtomasyonGunluk _gunluk;

    public StokOtomasyonService(
        IDbContextFactory<AppDbContext> dbFactory,
        IOtomasyonAyarService ayar,
        IOtomasyonGunluk gunluk)
    {
        _dbFactory = dbFactory;
        _ayar = ayar;
        _gunluk = gunluk;
    }

    public async Task<int> KontrolEtAsync(bool ayarGormezdenGel = false, CancellationToken cancellationToken = default)
    {
        if (!ayarGormezdenGel && !_ayar.Yukle().StokSiparisAcik)
        {
            return 0;
        }

        await Kapi.WaitAsync(cancellationToken);
        try
        {
            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
            var acikUrunler = await db.TedarikSiparisler
                .Where(x => x.Durum == TedarikDurumu.Beklemede)
                .Select(x => x.UrunId)
                .ToListAsync(cancellationToken);
            var acik = acikUrunler.ToHashSet();

            var urunler = await db.Urunler
                .Where(x => x.KritikStokSeviyesi > 0 && x.StokMiktari <= x.KritikStokSeviyesi)
                .ToListAsync(cancellationToken);

            var adlar = new List<string>();
            foreach (var urun in urunler)
            {
                if (acik.Contains(urun.Id))
                {
                    continue;
                }

                var miktar = Math.Round((urun.KritikStokSeviyesi * 2m) - urun.StokMiktari, 3);
                if (miktar < 1m)
                {
                    miktar = 1m;
                }

                db.TedarikSiparisler.Add(new TedarikSiparis
                {
                    UrunId = urun.Id,
                    Miktar = miktar,
                    OlusturmaTarihi = DateTime.Now,
                    Durum = TedarikDurumu.Beklemede,
                    Not = $"Otomatik: stok {urun.StokMiktari:0.###}, kritik seviye {urun.KritikStokSeviyesi:0.###}."
                });
                adlar.Add(urun.UrunAdi);
            }

            if (adlar.Count == 0)
            {
                return 0;
            }

            await db.SaveChangesAsync(cancellationToken);
            await _gunluk.EkleAsync(
                "Stok",
                $"{adlar.Count} tedarik siparişi açıldı: {string.Join(", ", adlar)}",
                cancellationToken);
            return adlar.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            try
            {
                await _gunluk.EkleAsync("Stok", "Stok kontrolü yapılamadı: " + ex.Message, cancellationToken);
            }
            catch (Exception logEx) when (logEx is not OperationCanceledException)
            {
            }

            return 0;
        }
        finally
        {
            Kapi.Release();
        }
    }

    public async Task<IReadOnlyList<TedarikSiparis>> ListeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.TedarikSiparisler
            .AsNoTracking()
            .Include(x => x.Urun)
            .OrderByDescending(x => x.OlusturmaTarihi)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task TeslimAlAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        var siparis = await db.TedarikSiparisler
            .Include(x => x.Urun)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Tedarik siparişi bulunamadı.");

        if (siparis.Durum != TedarikDurumu.Beklemede)
        {
            throw new InvalidOperationException("Yalnızca bekleyen sipariş teslim alınabilir.");
        }

        siparis.Urun.StokMiktari += siparis.Miktar;
        siparis.Durum = TedarikDurumu.TeslimAlindi;
        siparis.TeslimTarihi = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _gunluk.EkleAsync(
            "Stok",
            $"{siparis.Urun.UrunAdi} teslim alındı, stoka {siparis.Miktar:0.###} {siparis.Urun.Birim} eklendi.",
            cancellationToken);
    }

    public async Task IptalAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var siparis = await db.TedarikSiparisler
            .Include(x => x.Urun)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Tedarik siparişi bulunamadı.");

        if (siparis.Durum != TedarikDurumu.Beklemede)
        {
            throw new InvalidOperationException("Yalnızca bekleyen sipariş iptal edilebilir.");
        }

        siparis.Durum = TedarikDurumu.Iptal;
        await db.SaveChangesAsync(cancellationToken);
        await _gunluk.EkleAsync("Stok", $"{siparis.Urun.UrunAdi} tedarik siparişi iptal edildi.", cancellationToken);
    }
}
