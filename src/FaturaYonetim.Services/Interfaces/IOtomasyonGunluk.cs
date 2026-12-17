using FaturaYonetim.Core.Models;

namespace FaturaYonetim.Services.Interfaces;

public interface IOtomasyonGunluk
{
    Task EkleAsync(string tur, string mesaj, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtomasyonKaydi>> SonAsync(int adet = 40, CancellationToken cancellationToken = default);
}
