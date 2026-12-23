namespace FaturaYonetim.Services.Dtos;

public sealed class TahminSatiri
{
    public string UrunAdi { get; init; } = string.Empty;
    public decimal MevcutStok { get; init; }
    public decimal SonOtuzGunSatis { get; init; }
    public float TahminiHaftalikSatis { get; init; }
    public string Yontem { get; init; } = string.Empty;
    public string Oneri { get; init; } = string.Empty;
}
