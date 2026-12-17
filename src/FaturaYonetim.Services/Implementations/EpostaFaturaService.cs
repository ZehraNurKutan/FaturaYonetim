using System.Security.Cryptography;
using System.Text;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Eposta;
using FaturaYonetim.Services.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace FaturaYonetim.Services.Implementations;

public class EpostaFaturaService : IEpostaFaturaService
{
    private static readonly SemaphoreSlim Kapi = new(1, 1);
    private static string? _sonBaglantiHatasi;

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly IOtomasyonAyarService _ayar;
    private readonly IOtomasyonGunluk _gunluk;
    private readonly IStokOtomasyonService _stok;

    public EpostaFaturaService(
        IDbContextFactory<AppDbContext> dbFactory,
        IOtomasyonAyarService ayar,
        IOtomasyonGunluk gunluk,
        IStokOtomasyonService stok)
    {
        _dbFactory = dbFactory;
        _ayar = ayar;
        _gunluk = gunluk;
        _stok = stok;
    }

    public async Task<EpostaKontrolSonucu> KontrolEtAsync(CancellationToken cancellationToken = default)
    {
        var ayar = _ayar.Yukle();
        if (!ayar.EpostaFaturaAcik)
        {
            return new EpostaKontrolSonucu { Mesaj = "E-posta faturası kapalı. Önce ayarı açıp kaydedin." };
        }

        if (string.IsNullOrWhiteSpace(ayar.ImapSunucu) || string.IsNullOrWhiteSpace(ayar.ImapKullanici) || string.IsNullOrWhiteSpace(ayar.ImapSifre))
        {
            return new EpostaKontrolSonucu { Mesaj = "Sunucu, kullanıcı ve şifre dolu olmalı." };
        }

        await Kapi.WaitAsync(cancellationToken);
        try
        {
            using var client = new ImapClient();
            client.Timeout = 20000;
            var guvenlik = ayar.ImapSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.None;
            await client.ConnectAsync(ayar.ImapSunucu.Trim(), ayar.ImapPort, guvenlik, cancellationToken);
            await client.AuthenticateAsync(ayar.ImapKullanici.Trim(), ayar.ImapSifre, cancellationToken);
            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);

            var uids = await inbox.SearchAsync(
                SearchQuery.NotSeen.And(SearchQuery.SubjectContains("fatura")),
                cancellationToken);

            var olusan = 0;
            var atlanan = 0;
            foreach (var uid in uids.Take(15))
            {
                var mesaj = await inbox.GetMessageAsync(uid, cancellationToken);
                var sonuc = await IsleAsync(mesaj, cancellationToken);
                if (sonuc.FaturaAcildi)
                {
                    olusan++;
                }
                else
                {
                    atlanan++;
                }

                await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);
            }

            await client.DisconnectAsync(true, cancellationToken);
            _sonBaglantiHatasi = null;
            if (olusan > 0)
            {
                await _stok.KontrolEtAsync(cancellationToken: cancellationToken);
            }

            if (uids.Count == 0)
            {
                return new EpostaKontrolSonucu { Mesaj = "Konusu FATURA olan okunmamış posta yok." };
            }

            var ozet = $"{olusan} fatura açıldı.";
            if (atlanan > 0)
            {
                ozet += $" {atlanan} posta işlenemedi; ayrıntı günlükte.";
            }

            return new EpostaKontrolSonucu { OlusanFatura = olusan, Mesaj = ozet };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var metin = "Posta kutusuna bağlanılamadı: " + ex.Message;
            if (!string.Equals(_sonBaglantiHatasi, metin, StringComparison.Ordinal))
            {
                _sonBaglantiHatasi = metin;
                await _gunluk.EkleAsync("E-posta", metin, cancellationToken);
            }

            return new EpostaKontrolSonucu { Mesaj = metin };
        }
        finally
        {
            Kapi.Release();
        }
    }

    private async Task<(bool FaturaAcildi, string Ozet)> IsleAsync(MimeMessage mesaj, CancellationToken cancellationToken)
    {
        var messageId = MesajKimligi(mesaj);
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        if (await db.EpostaIsaretleri.AnyAsync(x => x.MessageId == messageId, cancellationToken))
        {
            return (false, "Daha önce işlendi.");
        }

        var ayik = EpostaFaturaAyiklayici.Ayikla(Govde(mesaj));
        if (!ayik.Gecerli)
        {
            await IsaretleAsync(db, messageId, false, ayik.Hata ?? "Okunamadı", cancellationToken);
            await _gunluk.EkleAsync("E-posta", (mesaj.Subject ?? "Posta") + ": " + ayik.Hata, cancellationToken);
            return (false, ayik.Hata ?? "Okunamadı");
        }

        try
        {
            var faturaNo = await FaturaOlusturAsync(db, ayik, cancellationToken);
            await IsaretleAsync(db, messageId, true, faturaNo, cancellationToken);
            await _gunluk.EkleAsync("E-posta", $"{faturaNo} açıldı ({ayik.MusteriAd}).", cancellationToken);
            return (true, faturaNo);
        }
        catch (InvalidOperationException ex)
        {
            await using var hataDb = await _dbFactory.CreateDbContextAsync(cancellationToken);
            await IsaretleAsync(hataDb, messageId, false, ex.Message, cancellationToken);
            await _gunluk.EkleAsync("E-posta", (mesaj.Subject ?? "Posta") + ": " + ex.Message, cancellationToken);
            return (false, ex.Message);
        }
    }

    private static async Task<string> FaturaOlusturAsync(AppDbContext db, EpostaAyiklama ayik, CancellationToken cancellationToken)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var (ad, soyad) = BolAd(ayik.MusteriAd);
        var musteri = await BulVeyaEkleMusteriAsync(db, ad, soyad, ayik.Email, cancellationToken);
        var urunler = await db.Urunler.ToListAsync(cancellationToken);

        var cozum = new List<(Urun Urun, decimal Miktar)>();
        foreach (var grup in ayik.Kalemler.GroupBy(x => x.UrunAdi.Trim(), StringComparer.CurrentCultureIgnoreCase))
        {
            var urun = urunler.FirstOrDefault(x => string.Equals(x.UrunAdi.Trim(), grup.Key, StringComparison.CurrentCultureIgnoreCase))
                ?? throw new InvalidOperationException("Ürün bulunamadı: " + grup.Key);

            var miktar = grup.Sum(x => x.Miktar);
            if (urun.StokMiktari < miktar)
            {
                throw new InvalidOperationException($"Yetersiz stok: {urun.UrunAdi}. Mevcut {urun.StokMiktari:0.##} {urun.Birim}.");
            }

            cozum.Add((urun, miktar));
        }

        var kalemler = new List<SiparisKalemi>();
        decimal araToplam = 0;
        decimal kdv = 0;
        foreach (var (urun, miktar) in cozum)
        {
            urun.StokMiktari -= miktar;
            var satirAra = Math.Round(miktar * urun.BirimFiyat, 2);
            araToplam += satirAra;
            kdv += satirAra * (urun.KDVOrani / 100m);
            kalemler.Add(new SiparisKalemi
            {
                UrunId = urun.Id,
                Miktar = miktar,
                BirimFiyat = urun.BirimFiyat,
                AraToplam = satirAra
            });
        }

        var siparis = new Siparis
        {
            Musteri = musteri,
            SiparisTarihi = DateTime.Now,
            Durum = SiparisDurumu.Beklemede,
            ToplamTutar = Math.Round(araToplam, 2),
            Kalemler = kalemler
        };

        var faturaNo = await SiradakiFaturaNoAsync(db, cancellationToken);
        var fatura = new Fatura
        {
            Siparis = siparis,
            FaturaNo = faturaNo,
            FaturaTarihi = DateTime.Now,
            ToplamTutar = Math.Round(araToplam, 2),
            KDVTutari = Math.Round(kdv, 2),
            GenelToplam = Math.Round(araToplam + kdv, 2),
            OdemeDurumu = OdemeDurumu.Bekliyor
        };

        db.Faturalar.Add(fatura);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return faturaNo;
    }

    private static async Task<Musteri> BulVeyaEkleMusteriAsync(
        AppDbContext db,
        string ad,
        string soyad,
        string? email,
        CancellationToken cancellationToken)
    {
        Musteri? musteri = null;
        if (!string.IsNullOrWhiteSpace(email))
        {
            var posta = email.Trim().ToLowerInvariant();
            musteri = await db.Musteriler.FirstOrDefaultAsync(
                x => x.Email != null && x.Email.ToLower() == posta,
                cancellationToken);
        }

        musteri ??= await db.Musteriler.FirstOrDefaultAsync(
            x => x.Ad == ad && x.SoyadUnvan == soyad,
            cancellationToken);

        if (musteri is not null)
        {
            return musteri;
        }

        musteri = new Musteri
        {
            Ad = ad,
            SoyadUnvan = soyad,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            OlusturmaTarihi = DateTime.Now
        };
        db.Musteriler.Add(musteri);
        return musteri;
    }

    private static async Task<string> SiradakiFaturaNoAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var year = DateTime.Now.Year;
        var prefix = $"FTR-{year}-";
        var lastNo = await db.Faturalar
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

    private static async Task IsaretleAsync(
        AppDbContext db,
        string messageId,
        bool basarili,
        string ozet,
        CancellationToken cancellationToken)
    {
        if (ozet.Length > 200)
        {
            ozet = ozet[..200];
        }

        db.EpostaIsaretleri.Add(new EpostaIsaret
        {
            MessageId = messageId,
            Tarih = DateTime.Now,
            Basarili = basarili,
            Ozet = ozet
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string Govde(MimeMessage mesaj)
    {
        if (!string.IsNullOrWhiteSpace(mesaj.TextBody))
        {
            return mesaj.TextBody;
        }

        if (string.IsNullOrWhiteSpace(mesaj.HtmlBody))
        {
            return string.Empty;
        }

        return System.Text.RegularExpressions.Regex.Replace(mesaj.HtmlBody, "<[^>]+>", " ");
    }

    private static string MesajKimligi(MimeMessage mesaj)
    {
        var kimlik = mesaj.MessageId;
        if (string.IsNullOrWhiteSpace(kimlik))
        {
            var ham = (mesaj.Subject ?? string.Empty) + mesaj.Date.ToString("o") + mesaj.From;
            kimlik = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ham)));
        }

        return kimlik.Length <= 400 ? kimlik : kimlik[..400];
    }

    private static (string Ad, string Soyad) BolAd(string tam)
    {
        tam = tam.Trim();
        var bosluk = tam.LastIndexOf(' ');
        string ad;
        string soyad;
        if (bosluk <= 0)
        {
            ad = tam;
            soyad = "-";
        }
        else
        {
            ad = tam[..bosluk].Trim();
            soyad = tam[(bosluk + 1)..].Trim();
        }

        if (ad.Length > 100)
        {
            ad = ad[..100];
        }

        if (soyad.Length > 150)
        {
            soyad = soyad[..150];
        }

        return (ad, soyad);
    }
}
