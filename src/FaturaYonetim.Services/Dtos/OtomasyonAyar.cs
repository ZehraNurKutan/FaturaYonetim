namespace FaturaYonetim.Services.Dtos;

public sealed class OtomasyonAyar
{
    public bool GeceYedekAcik { get; set; } = true;
    public int YedekSaat { get; set; } = 2;
    public int YedekDakika { get; set; }
    public bool StokSiparisAcik { get; set; } = true;
    public bool EpostaFaturaAcik { get; set; }
    public string ImapSunucu { get; set; } = string.Empty;
    public int ImapPort { get; set; } = 993;
    public bool ImapSsl { get; set; } = true;
    public string ImapKullanici { get; set; } = string.Empty;
    public string ImapSifre { get; set; } = string.Empty;
    public int EpostaAralikDakika { get; set; } = 15;
}
