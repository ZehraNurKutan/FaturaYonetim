using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public static class DemoVeri
{
    public static async Task EnsureAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var musteriler = await db.Musteriler.ToListAsync(cancellationToken);
        var yeniler = new List<Musteri>();
        if (musteriler.All(x => x.Email != "zehra.kutan@ornek.local") &&
            musteriler.All(x => !(x.Ad == "zehra" && x.SoyadUnvan == "kutan")))
        {
            yeniler.Add(new Musteri { Ad = "Zehra", SoyadUnvan = "Kutan", TelNo = "05001112233", Email = "zehra.kutan@ornek.local", VergiNo = "1111111111", VergiDairesi = "Kadıköy", Adres = "İstanbul" });
        }

        if (musteriler.All(x => x.Email != "can.yilmaz@ornek.local"))
        {
            yeniler.Add(new Musteri { Ad = "Can", SoyadUnvan = "Yılmaz", TelNo = "05005556677", Email = "can.yilmaz@ornek.local", VergiNo = "2222222222", VergiDairesi = "Çankaya", Adres = "Ankara" });
        }

        if (musteriler.All(x => x.Email != "siparis@marmara.local"))
        {
            yeniler.Add(new Musteri { Ad = "Marmara", SoyadUnvan = "Kırtasiye", TelNo = "02123334455", Email = "siparis@marmara.local", VergiNo = "3333333333", VergiDairesi = "Şişli", Adres = "İstanbul" });
        }

        if (yeniler.Count > 0)
        {
            db.Musteriler.AddRange(yeniler);
            await db.SaveChangesAsync(cancellationToken);
            musteriler.AddRange(yeniler);
        }

        var urunler = await db.Urunler.ToListAsync(cancellationToken);
        if (urunler.Count == 0)
        {
            urunler =
            [
                new() { UrunAdi = "A4 Defter", Birim = "Adet", BirimFiyat = 45m, KDVOrani = 20m, StokMiktari = 220m, KritikStokSeviyesi = 10m },
                new() { UrunAdi = "Tükenmez Kalem", Birim = "Adet", BirimFiyat = 12m, KDVOrani = 20m, StokMiktari = 320m, KritikStokSeviyesi = 20m },
                new() { UrunAdi = "Dosya", Birim = "Adet", BirimFiyat = 25m, KDVOrani = 20m, StokMiktari = 180m, KritikStokSeviyesi = 10m },
                new() { UrunAdi = "Klasör", Birim = "Adet", BirimFiyat = 60m, KDVOrani = 20m, StokMiktari = 140m, KritikStokSeviyesi = 8m },
                new() { UrunAdi = "Toner", Birim = "Adet", BirimFiyat = 420m, KDVOrani = 20m, StokMiktari = 48m, KritikStokSeviyesi = 5m }
            ];
            db.Urunler.AddRange(urunler);
            await db.SaveChangesAsync(cancellationToken);
        }

        var siparisAdedi = await db.Siparisler.CountAsync(cancellationToken);
        if (siparisAdedi >= 45)
        {
            await KritikTonerAsync(db, cancellationToken);
            return;
        }

        foreach (var urun in urunler)
        {
            if (urun.StokMiktari < 80 && urun.UrunAdi != "Toner")
            {
                urun.StokMiktari = 80;
            }
        }

        var bugun = DateTime.Today;
        var sira = siparisAdedi + 1;
        for (var gun = 44; gun >= 0; gun--)
        {
            var tarih = bugun.AddDays(-gun);
            if (await db.Siparisler.AnyAsync(x => x.SiparisTarihi >= tarih && x.SiparisTarihi < tarih.AddDays(1), cancellationToken))
            {
                continue;
            }

            var musteri = musteriler[sira % musteriler.Count];
            var kalemler = new List<SiparisKalemi>();
            decimal toplam = 0;
            for (var i = 0; i < urunler.Count; i++)
            {
                if ((gun + i) % 2 == 1 && i != sira % urunler.Count)
                {
                    continue;
                }

                var urun = urunler[i];
                var miktar = 1 + ((sira + i) % 3);
                if (urun.StokMiktari < miktar)
                {
                    urun.StokMiktari = miktar + 10;
                }

                urun.StokMiktari -= miktar;
                var ara = Math.Round(miktar * urun.BirimFiyat, 2);
                toplam += ara;
                kalemler.Add(new SiparisKalemi
                {
                    UrunId = urun.Id,
                    Miktar = miktar,
                    BirimFiyat = urun.BirimFiyat,
                    AraToplam = ara
                });
            }

            if (kalemler.Count == 0)
            {
                continue;
            }

            var siparis = new Siparis
            {
                MusteriId = musteri.Id,
                SiparisTarihi = tarih.AddHours(10 + (sira % 6)),
                TeslimTarihi = tarih.AddDays(2),
                Durum = gun == 0 ? SiparisDurumu.Beklemede : SiparisDurumu.Tamamlandi,
                ToplamTutar = toplam,
                Kalemler = kalemler
            };
            db.Siparisler.Add(siparis);
            await db.SaveChangesAsync(cancellationToken);

            if (gun >= 3)
            {
                var kdv = Math.Round(toplam * 0.20m, 2);
                db.Faturalar.Add(new Fatura
                {
                    SiparisId = siparis.Id,
                    FaturaNo = await SonrakiFaturaNoAsync(db, bugun.Year, cancellationToken),
                    FaturaTarihi = siparis.SiparisTarihi.AddHours(2),
                    ToplamTutar = toplam,
                    KDVTutari = kdv,
                    GenelToplam = toplam + kdv,
                    OdemeDurumu = gun > 10 ? OdemeDurumu.Odendi : OdemeDurumu.Bekliyor
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            sira++;
        }

        await KritikTonerAsync(db, cancellationToken);
    }

    private static async Task KritikTonerAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var toner = await db.Urunler.FirstOrDefaultAsync(x => x.UrunAdi == "Toner", cancellationToken);
        if (toner is null)
        {
            return;
        }

        toner.StokMiktari = 3m;
        if (toner.KritikStokSeviyesi < 5m)
        {
            toner.KritikStokSeviyesi = 5m;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<string> SonrakiFaturaNoAsync(AppDbContext db, int year, CancellationToken cancellationToken)
    {
        var prefix = $"FTR-{year}-";
        var lastNo = await db.Faturalar
            .AsNoTracking()
            .Where(x => x.FaturaNo.StartsWith(prefix))
            .Select(x => x.FaturaNo)
            .OrderByDescending(x => x)
            .FirstOrDefaultAsync(cancellationToken);

        var sira = 1;
        if (lastNo is not null && lastNo.Length > prefix.Length && int.TryParse(lastNo[prefix.Length..], out var mevcut))
        {
            sira = mevcut + 1;
        }

        return prefix + sira.ToString("0000");
    }
}
