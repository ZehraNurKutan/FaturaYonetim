using FaturaYonetim.Services.Dtos;

namespace FaturaYonetim.Services.Interfaces;

public interface IYedekService
{
    YedekBilgi GetBilgi();
    Task YedekAlAsync(string hedefYol, CancellationToken cancellationToken = default);
    Task<string> GeriYukleAsync(string kaynakYol, CancellationToken cancellationToken = default);
}
