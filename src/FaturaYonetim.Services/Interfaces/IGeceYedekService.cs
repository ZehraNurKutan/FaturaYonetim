namespace FaturaYonetim.Services.Interfaces;

public interface IGeceYedekService
{
    Task<string?> PlanliYedekAsync(CancellationToken cancellationToken = default);
    Task<string> SimdiYedekAsync(CancellationToken cancellationToken = default);
    string SonYedekMetni();
}
