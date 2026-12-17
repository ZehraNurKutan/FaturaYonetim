using System.Text.Json;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;
using FaturaYonetim.Services.Security;

namespace FaturaYonetim.Services.Implementations;

public class OtomasyonAyarService : IOtomasyonAyarService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly object _kilit = new();

    public OtomasyonAyar Yukle()
    {
        lock (_kilit)
        {
            var yol = DosyaYolu();
            if (!File.Exists(yol))
            {
                return new OtomasyonAyar();
            }

            try
            {
                var json = File.ReadAllText(yol);
                var dosya = JsonSerializer.Deserialize<DosyaAyar>(json, Json) ?? new DosyaAyar();
                return new OtomasyonAyar
                {
                    GeceYedekAcik = dosya.GeceYedekAcik,
                    YedekSaat = Clamp(dosya.YedekSaat, 0, 23),
                    YedekDakika = Clamp(dosya.YedekDakika, 0, 59),
                    StokSiparisAcik = dosya.StokSiparisAcik,
                    EpostaFaturaAcik = dosya.EpostaFaturaAcik,
                    ImapSunucu = dosya.ImapSunucu?.Trim() ?? string.Empty,
                    ImapPort = Clamp(dosya.ImapPort == 0 ? 993 : dosya.ImapPort, 1, 65535),
                    ImapSsl = dosya.ImapSsl,
                    ImapKullanici = dosya.ImapKullanici?.Trim() ?? string.Empty,
                    ImapSifre = YerelSifre.Ac(dosya.ImapSifreKoruma ?? string.Empty),
                    EpostaAralikDakika = Clamp(dosya.EpostaAralikDakika == 0 ? 15 : dosya.EpostaAralikDakika, 1, 240)
                };
            }
            catch (JsonException)
            {
                return new OtomasyonAyar();
            }
        }
    }

    public void Kaydet(OtomasyonAyar ayar)
    {
        var dosya = new DosyaAyar
        {
            GeceYedekAcik = ayar.GeceYedekAcik,
            YedekSaat = Clamp(ayar.YedekSaat, 0, 23),
            YedekDakika = Clamp(ayar.YedekDakika, 0, 59),
            StokSiparisAcik = ayar.StokSiparisAcik,
            EpostaFaturaAcik = ayar.EpostaFaturaAcik,
            ImapSunucu = ayar.ImapSunucu?.Trim() ?? string.Empty,
            ImapPort = Clamp(ayar.ImapPort, 1, 65535),
            ImapSsl = ayar.ImapSsl,
            ImapKullanici = ayar.ImapKullanici?.Trim() ?? string.Empty,
            ImapSifreKoruma = YerelSifre.Gizle(ayar.ImapSifre ?? string.Empty),
            EpostaAralikDakika = Clamp(ayar.EpostaAralikDakika, 1, 240)
        };

        lock (_kilit)
        {
            var yol = DosyaYolu();
            File.WriteAllText(yol, JsonSerializer.Serialize(dosya, Json));
        }
    }

    private static string DosyaYolu() => Path.Combine(DatabasePaths.GetFolder(), "otomasyon.json");

    private static int Clamp(int value, int min, int max) => Math.Min(max, Math.Max(min, value));

    private sealed class DosyaAyar
    {
        public bool GeceYedekAcik { get; set; } = true;
        public int YedekSaat { get; set; } = 2;
        public int YedekDakika { get; set; }
        public bool StokSiparisAcik { get; set; } = true;
        public bool EpostaFaturaAcik { get; set; }
        public string? ImapSunucu { get; set; }
        public int ImapPort { get; set; } = 993;
        public bool ImapSsl { get; set; } = true;
        public string? ImapKullanici { get; set; }
        public string? ImapSifreKoruma { get; set; }
        public int EpostaAralikDakika { get; set; } = 15;
    }
}
