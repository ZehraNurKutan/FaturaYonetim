using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using FaturaYonetim.Services.Security;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class KullaniciService : IKullaniciService
{
    public const string DefaultUserName = "admin";
    public const string DefaultPassword = "admin";
    public const int MinSifreUzunlugu = 4;

    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public KullaniciService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task EnsureDefaultAdminAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        if (await db.Kullanicilar.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Kullanicilar.Add(new Kullanici
        {
            KullaniciAdi = DefaultUserName,
            SifreHash = PasswordHasher.Hash(DefaultPassword),
            AdSoyad = "Yönetici",
            Rol = KullaniciRol.Admin,
            Aktif = true
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Kullanici?> AuthenticateAsync(string kullaniciAdi, string sifre, CancellationToken cancellationToken = default)
    {
        var ad = kullaniciAdi.Trim();
        sifre = sifre.Trim();
        if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrEmpty(sifre))
        {
            return null;
        }

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var kullanici = await db.Kullanicilar
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.KullaniciAdi == ad, cancellationToken);

        if (kullanici is null || !kullanici.Aktif)
        {
            return null;
        }

        if (!PasswordHasher.Verify(sifre, kullanici.SifreHash))
        {
            return null;
        }

        kullanici.SifreHash = string.Empty;
        return kullanici;
    }

    public async Task<IReadOnlyList<Kullanici>> SearchAsync(string? term, int actorId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var actor = await RequireActorAsync(db, actorId, cancellationToken);
        var query = db.Kullanicilar.AsNoTracking().AsQueryable();

        if (actor.Rol != KullaniciRol.Admin)
        {
            query = query.Where(x => x.Id == actorId);
        }

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(x => x.KullaniciAdi.Contains(term) || x.AdSoyad.Contains(term));
        }

        var list = await query
            .OrderBy(x => x.KullaniciAdi)
            .ToListAsync(cancellationToken);

        foreach (var kullanici in list)
        {
            kullanici.SifreHash = string.Empty;
        }

        return list;
    }

    public async Task<Kullanici?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var kullanici = await db.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (kullanici is not null)
        {
            kullanici.SifreHash = string.Empty;
        }

        return kullanici;
    }

    public async Task<Kullanici> CreateAsync(
        string kullaniciAdi,
        string sifre,
        string adSoyad,
        KullaniciRol rol,
        int actorId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var actor = await RequireActorAsync(db, actorId, cancellationToken);
        EnsureAdmin(actor);

        var ad = NormalizeUserName(kullaniciAdi);
        await EnsureUniqueUserNameAsync(db, ad, null, cancellationToken);
        EnsurePassword(sifre);

        var kullanici = new Kullanici
        {
            KullaniciAdi = ad,
            SifreHash = PasswordHasher.Hash(sifre),
            AdSoyad = NormalizeName(adSoyad),
            Rol = rol,
            Aktif = true
        };

        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync(cancellationToken);
        kullanici.SifreHash = string.Empty;
        return kullanici;
    }

    public async Task UpdateAsync(
        int id,
        string kullaniciAdi,
        string adSoyad,
        KullaniciRol rol,
        bool aktif,
        int actorId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var actor = await RequireActorAsync(db, actorId, cancellationToken);
        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        if (actor.Rol != KullaniciRol.Admin && actor.Id != id)
        {
            throw new InvalidOperationException("Başka bir kullanıcıyı düzenleyemezsiniz.");
        }

        var ad = NormalizeUserName(kullaniciAdi);
        await EnsureUniqueUserNameAsync(db, ad, id, cancellationToken);

        if (actor.Rol != KullaniciRol.Admin)
        {
            kullanici.KullaniciAdi = ad;
            kullanici.AdSoyad = NormalizeName(adSoyad);
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        if (id == actorId && !aktif)
        {
            throw new InvalidOperationException("Kendi hesabınızı pasif yapamazsınız.");
        }

        if (kullanici.Rol == KullaniciRol.Admin && rol != KullaniciRol.Admin && await IsLastAdminAsync(db, id, cancellationToken))
        {
            throw new InvalidOperationException("Son yönetici rolü düşürülemez.");
        }

        if (kullanici.Rol == KullaniciRol.Admin && !aktif && await IsLastAdminAsync(db, id, cancellationToken))
        {
            throw new InvalidOperationException("Son yönetici pasif yapılamaz.");
        }

        kullanici.KullaniciAdi = ad;
        kullanici.AdSoyad = NormalizeName(adSoyad);
        kullanici.Rol = rol;
        kullanici.Aktif = aktif;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(
        int id,
        string yeniSifre,
        string? mevcutSifre,
        int actorId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var actor = await RequireActorAsync(db, actorId, cancellationToken);
        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        if (actor.Rol != KullaniciRol.Admin && actor.Id != id)
        {
            throw new InvalidOperationException("Başka bir kullanıcının şifresini değiştiremezsiniz.");
        }

        if (actor.Id == id)
        {
            if (string.IsNullOrEmpty(mevcutSifre) || !PasswordHasher.Verify(mevcutSifre, kullanici.SifreHash))
            {
                throw new InvalidOperationException("Mevcut şifre hatalı.");
            }
        }

        EnsurePassword(yeniSifre);
        kullanici.SifreHash = PasswordHasher.Hash(yeniSifre);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, int actorId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var actor = await RequireActorAsync(db, actorId, cancellationToken);
        EnsureAdmin(actor);

        if (id == actorId)
        {
            throw new InvalidOperationException("Kendi hesabınızı silemezsiniz.");
        }

        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (kullanici is null)
        {
            return;
        }

        if (kullanici.Rol == KullaniciRol.Admin && await IsLastAdminAsync(db, id, cancellationToken))
        {
            throw new InvalidOperationException("Son yönetici silinemez.");
        }

        db.Kullanicilar.Remove(kullanici);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Kullanici> RequireActorAsync(AppDbContext db, int actorId, CancellationToken cancellationToken)
    {
        var actor = await db.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(x => x.Id == actorId, cancellationToken);
        if (actor is null || !actor.Aktif)
        {
            throw new InvalidOperationException("Oturum geçersiz.");
        }

        return actor;
    }

    private static void EnsureAdmin(Kullanici actor)
    {
        if (actor.Rol != KullaniciRol.Admin)
        {
            throw new InvalidOperationException("Bu işlem için yönetici yetkisi gerekir.");
        }
    }

    private static async Task EnsureUniqueUserNameAsync(AppDbContext db, string kullaniciAdi, int? exceptId, CancellationToken cancellationToken)
    {
        var exists = await db.Kullanicilar.AnyAsync(
            x => x.KullaniciAdi == kullaniciAdi && (!exceptId.HasValue || x.Id != exceptId.Value),
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("Bu kullanıcı adı zaten kayıtlı.");
        }
    }

    private static async Task<bool> IsLastAdminAsync(AppDbContext db, int exceptId, CancellationToken cancellationToken)
    {
        return !await db.Kullanicilar.AnyAsync(
            x => x.Id != exceptId && x.Rol == KullaniciRol.Admin && x.Aktif,
            cancellationToken);
    }

    private static string NormalizeUserName(string kullaniciAdi)
    {
        var ad = kullaniciAdi.Trim();
        if (ad.Length < 3)
        {
            throw new InvalidOperationException("Kullanıcı adı en az 3 karakter olmalıdır.");
        }

        if (ad.Contains(' '))
        {
            throw new InvalidOperationException("Kullanıcı adı boşluk içeremez.");
        }

        return ad;
    }

    private static string NormalizeName(string adSoyad)
    {
        var ad = adSoyad.Trim();
        if (string.IsNullOrWhiteSpace(ad))
        {
            throw new InvalidOperationException("Ad soyad zorunludur.");
        }

        return ad;
    }

    private static void EnsurePassword(string sifre)
    {
        if (string.IsNullOrEmpty(sifre) || sifre.Length < MinSifreUzunlugu)
        {
            throw new InvalidOperationException($"Şifre en az {MinSifreUzunlugu} karakter olmalıdır.");
        }
    }
}
