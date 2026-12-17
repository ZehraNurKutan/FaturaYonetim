using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IKullaniciService
{
    Task EnsureDefaultAdminAsync(CancellationToken cancellationToken = default);
    Task<Kullanici?> AuthenticateAsync(string kullaniciAdi, string sifre, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Kullanici>> SearchAsync(string? term, int actorId, CancellationToken cancellationToken = default);
    Task<Kullanici?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Kullanici> CreateAsync(string kullaniciAdi, string sifre, string adSoyad, KullaniciRol rol, int actorId, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, string kullaniciAdi, string adSoyad, KullaniciRol rol, bool aktif, int actorId, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int id, string yeniSifre, string? mevcutSifre, int actorId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, int actorId, CancellationToken cancellationToken = default);
}
