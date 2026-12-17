using FaturaYonetim.Core.Enums;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class RaporService : IRaporService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public RaporService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<DashboardOzet> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        var bugunSiparisler = await db.Siparisler
            .AsNoTracking()
            .Where(x => x.SiparisTarihi >= bugun && x.SiparisTarihi < yarin && x.Durum != SiparisDurumu.Iptal)
            .ToListAsync(cancellationToken);

        var bekleyenFaturalar = await db.Faturalar
            .AsNoTracking()
            .Where(x => x.OdemeDurumu != OdemeDurumu.Odendi)
            .ToListAsync(cancellationToken);

        var acikSiparis = await db.Siparisler
            .AsNoTracking()
            .CountAsync(x => x.Durum != SiparisDurumu.Iptal && x.Durum != SiparisDurumu.Tamamlandi, cancellationToken);

        var toplamMusteri = await db.Musteriler.AsNoTracking().CountAsync(cancellationToken);
        var toplamUrun = await db.Urunler.AsNoTracking().CountAsync(cancellationToken);

        var sonSiparisler = await db.Siparisler
            .AsNoTracking()
            .Include(x => x.Musteri)
            .OrderByDescending(x => x.SiparisTarihi)
            .ThenByDescending(x => x.Id)
            .Take(5)
            .ToListAsync(cancellationToken);

        var sonFaturalar = await db.Faturalar
            .AsNoTracking()
            .Include(x => x.Siparis)
            .ThenInclude(x => x.Musteri)
            .OrderByDescending(x => x.FaturaTarihi)
            .ThenByDescending(x => x.Id)
            .Take(5)
            .ToListAsync(cancellationToken);

        var kritikAdaylar = await db.Urunler
            .AsNoTracking()
            .Where(x => x.StokMiktari <= x.KritikStokSeviyesi)
            .ToListAsync(cancellationToken);

        var kritikStokAdedi = kritikAdaylar.Count;
        var kritikStoklar = kritikAdaylar
            .OrderBy(x => x.StokMiktari)
            .Take(8)
            .ToList();

        return new DashboardOzet
        {
            BugunSiparisAdedi = bugunSiparisler.Count,
            BugunCiro = bugunSiparisler.Sum(x => x.ToplamTutar),
            BekleyenFaturaAdedi = bekleyenFaturalar.Count,
            BekleyenFaturaTutari = bekleyenFaturalar.Sum(x => x.GenelToplam),
            AcikSiparisAdedi = acikSiparis,
            KritikStokAdedi = kritikStokAdedi,
            ToplamMusteri = toplamMusteri,
            ToplamUrun = toplamUrun,
            SonSiparisler = sonSiparisler
                .Select(x => new HareketSatiri(
                    x.Id,
                    x.Musteri.TamAd,
                    $"Sipariş #{x.Id}",
                    x.SiparisTarihi,
                    x.ToplamTutar,
                    DurumMetni(x.Durum)))
                .ToList(),
            SonFaturalar = sonFaturalar
                .Select(x => new HareketSatiri(
                    x.Id,
                    x.FaturaNo,
                    x.Siparis.Musteri.TamAd,
                    x.FaturaTarihi,
                    x.GenelToplam,
                    OdemeMetni(x.OdemeDurumu)))
                .ToList(),
            KritikStoklar = kritikStoklar
                .Select(x => new KritikStokSatiri(x.Id, x.UrunAdi, x.Birim, x.StokMiktari, x.KritikStokSeviyesi))
                .ToList()
        };
    }

    public async Task<SatisRaporu> GetSatisRaporuAsync(DateTime baslangic, DateTime bitis, CancellationToken cancellationToken = default)
    {
        var (start, endExclusive) = Normalize(baslangic, bitis);
        var aylik = (endExclusive - start).TotalDays > 62;

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var siparisler = await db.Siparisler
            .AsNoTracking()
            .Include(x => x.Musteri)
            .Where(x => x.SiparisTarihi >= start && x.SiparisTarihi < endExclusive && x.Durum != SiparisDurumu.Iptal)
            .ToListAsync(cancellationToken);

        var faturalar = await db.Faturalar
            .AsNoTracking()
            .Where(x => x.FaturaTarihi >= start && x.FaturaTarihi < endExclusive)
            .ToListAsync(cancellationToken);

        var kalemler = await db.SiparisKalemleri
            .AsNoTracking()
            .Include(x => x.Urun)
            .Include(x => x.Siparis)
            .Where(x => x.Siparis.SiparisTarihi >= start
                        && x.Siparis.SiparisTarihi < endExclusive
                        && x.Siparis.Durum != SiparisDurumu.Iptal)
            .ToListAsync(cancellationToken);

        var enCokSatanlar = kalemler
            .GroupBy(x => new { x.UrunId, Ad = x.Urun?.UrunAdi ?? $"Ürün #{x.UrunId}" })
            .Select(g => new UrunSatisSatiri(g.Key.UrunId, g.Key.Ad, g.Sum(x => x.Miktar), g.Sum(x => x.AraToplam)))
            .OrderByDescending(x => x.Tutar)
            .Take(10)
            .ToList();

        var musteriCiro = siparisler
            .GroupBy(x => new { x.MusteriId, Ad = x.Musteri.TamAd })
            .Select(g => new MusteriCiroSatiri(g.Key.MusteriId, g.Key.Ad, g.Count(), g.Sum(x => x.ToplamTutar)))
            .OrderByDescending(x => x.Tutar)
            .Take(10)
            .ToList();

        return new SatisRaporu
        {
            Baslangic = start,
            Bitis = endExclusive.AddDays(-1),
            AylikGrup = aylik,
            SiparisAdedi = siparisler.Count,
            SiparisCiro = siparisler.Sum(x => x.ToplamTutar),
            FaturaAdedi = faturalar.Count,
            FaturaCiro = faturalar.Sum(x => x.GenelToplam),
            TahsilEdilen = faturalar.Where(x => x.OdemeDurumu == OdemeDurumu.Odendi).Sum(x => x.GenelToplam),
            BekleyenTahsilat = faturalar.Where(x => x.OdemeDurumu != OdemeDurumu.Odendi).Sum(x => x.GenelToplam),
            CiroSerisi = BuildSeries(siparisler.Select(x => (x.SiparisTarihi, x.ToplamTutar)), start, endExclusive, aylik),
            EnCokSatanlar = enCokSatanlar,
            MusteriCiro = musteriCiro
        };
    }

    private static IReadOnlyList<CiroNoktasi> BuildSeries(
        IEnumerable<(DateTime Tarih, decimal Tutar)> kaynak,
        DateTime start,
        DateTime endExclusive,
        bool aylik)
    {
        var grouped = kaynak
            .GroupBy(x => aylik
                ? new DateTime(x.Tarih.Year, x.Tarih.Month, 1)
                : x.Tarih.Date)
            .ToDictionary(
                g => g.Key,
                g => new CiroNoktasi(g.Key, g.Sum(x => x.Tutar), g.Count()));

        var list = new List<CiroNoktasi>();
        var last = endExclusive.AddDays(-1);
        var cursor = aylik ? new DateTime(start.Year, start.Month, 1) : start.Date;
        var stop = aylik ? new DateTime(last.Year, last.Month, 1) : last.Date;

        while (cursor <= stop)
        {
            list.Add(grouped.TryGetValue(cursor, out var nokta)
                ? nokta
                : new CiroNoktasi(cursor, 0, 0));
            cursor = aylik ? cursor.AddMonths(1) : cursor.AddDays(1);
        }

        return list;
    }

    private static (DateTime Start, DateTime EndExclusive) Normalize(DateTime baslangic, DateTime bitis)
    {
        var start = baslangic.Date;
        var end = bitis.Date;
        if (end < start)
        {
            (start, end) = (end, start);
        }

        return (start, end.AddDays(1));
    }

    private static string DurumMetni(SiparisDurumu durum) => durum switch
    {
        SiparisDurumu.Beklemede => "Beklemede",
        SiparisDurumu.Onaylandi => "Onaylandı",
        SiparisDurumu.Kargoda => "Kargoda",
        SiparisDurumu.Tamamlandi => "Tamamlandı",
        SiparisDurumu.Iptal => "İptal",
        _ => durum.ToString()
    };

    private static string OdemeMetni(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Odendi => "Ödendi",
        OdemeDurumu.Kismi => "Kısmi",
        OdemeDurumu.Bekliyor => "Bekliyor",
        _ => durum.ToString()
    };
}
