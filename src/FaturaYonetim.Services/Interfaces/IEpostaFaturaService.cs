namespace FaturaYonetim.Services.Interfaces;

public interface IEpostaFaturaService
{
    Task<EpostaKontrolSonucu> KontrolEtAsync(CancellationToken cancellationToken = default);
}

public sealed class EpostaKontrolSonucu
{
    public int OlusanFatura { get; init; }
    public string Mesaj { get; init; } = string.Empty;
}
