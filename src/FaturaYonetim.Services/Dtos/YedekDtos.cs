namespace FaturaYonetim.Services.Dtos;

public sealed class YedekBilgi
{
    public string Yol { get; init; } = string.Empty;
    public bool DosyaVar { get; init; }
    public long Boyut { get; init; }
    public DateTime? SonDegisiklik { get; init; }
}
