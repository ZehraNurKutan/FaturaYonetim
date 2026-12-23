using FaturaYonetim.Core.Enums;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace FaturaYonetim.Services.Implementations;

public class SatisTahminService : ISatisTahminService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public SatisTahminService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<TahminSatiri>> TahminEtAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var urunler = await db.Urunler.AsNoTracking().OrderBy(x => x.UrunAdi).ToListAsync(cancellationToken);
        var baslangic = DateTime.Today.AddDays(-60);
        var kalemler = await db.SiparisKalemleri
            .AsNoTracking()
            .Include(x => x.Siparis)
            .Where(x => x.Siparis.Durum != SiparisDurumu.Iptal && x.Siparis.SiparisTarihi >= baslangic)
            .ToListAsync(cancellationToken);

        var sonuc = new List<TahminSatiri>();
        foreach (var urun in urunler)
        {
            var urunKalem = kalemler.Where(x => x.UrunId == urun.Id).ToList();
            var seri = GunlukSeri(urunKalem, baslangic, DateTime.Today);
            var sonOtuz = urunKalem
                .Where(x => x.Siparis.SiparisTarihi >= DateTime.Today.AddDays(-30))
                .Sum(x => x.Miktar);

            float tahmin;
            string yontem;
            try
            {
                if (seri.Count(x => x > 0) >= 8 && seri.Count >= 14)
                {
                    tahmin = SsaTahmin(seri);
                    yontem = "ML.NET SSA zaman serisi";
                }
                else
                {
                    tahmin = OrtalamaHafta(seri);
                    yontem = "Yetersiz geçmiş: günlük ortalama";
                }
            }
            catch (Exception)
            {
                tahmin = OrtalamaHafta(seri);
                yontem = "Model kurulamadı: günlük ortalama";
            }

            if (tahmin < 0)
            {
                tahmin = 0;
            }

            var oneri = tahmin > (float)urun.StokMiktari
                ? "Tahmini satış stoktan yüksek. Tedarik düşünülmeli."
                : urun.StokKritik
                    ? "Stok kritik seviyede."
                    : "Stok, tahmini haftalık satışı karşılıyor.";

            sonuc.Add(new TahminSatiri
            {
                UrunAdi = urun.UrunAdi,
                MevcutStok = urun.StokMiktari,
                SonOtuzGunSatis = sonOtuz,
                TahminiHaftalikSatis = (float)Math.Round(tahmin, 2),
                Yontem = yontem,
                Oneri = oneri
            });
        }

        return sonuc;
    }

    private static List<float> GunlukSeri(List<Core.Models.SiparisKalemi> kalemler, DateTime bas, DateTime bit)
    {
        var map = kalemler
            .GroupBy(x => x.Siparis.SiparisTarihi.Date)
            .ToDictionary(g => g.Key, g => (float)g.Sum(x => x.Miktar));

        var seri = new List<float>();
        for (var gun = bas.Date; gun <= bit.Date; gun = gun.AddDays(1))
        {
            seri.Add(map.TryGetValue(gun, out var miktar) ? miktar : 0f);
        }

        return seri;
    }

    private static float OrtalamaHafta(List<float> seri)
    {
        if (seri.Count == 0)
        {
            return 0;
        }

        return seri.Average() * 7f;
    }

    private static float SsaTahmin(List<float> seri)
    {
        var ml = new MLContext(seed: 1);
        var data = ml.Data.LoadFromEnumerable(seri.Select(x => new SatisGozlem { Satis = x }));
        var pipeline = ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(SatisTahmini.Tahmin),
            inputColumnName: nameof(SatisGozlem.Satis),
            windowSize: 7,
            seriesLength: seri.Count,
            trainSize: seri.Count,
            horizon: 7);
        var model = pipeline.Fit(data);
        var engine = model.CreateTimeSeriesEngine<SatisGozlem, SatisTahmini>(ml);
        var tahmin = engine.Predict();
        return tahmin.Tahmin.Sum();
    }

    private sealed class SatisGozlem
    {
        public float Satis { get; set; }
    }

    private sealed class SatisTahmini
    {
        public float[] Tahmin { get; set; } = [];
    }
}
