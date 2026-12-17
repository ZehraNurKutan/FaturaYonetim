using System.Globalization;

namespace FaturaYonetim.Services.Eposta;

public sealed class EpostaAyiklama
{
    public bool Gecerli { get; init; }
    public string? Hata { get; init; }
    public string MusteriAd { get; init; } = string.Empty;
    public string? Email { get; init; }
    public List<EpostaKalem> Kalemler { get; init; } = new();
}

public sealed class EpostaKalem
{
    public string UrunAdi { get; init; } = string.Empty;
    public decimal Miktar { get; init; }
}

public static class EpostaFaturaAyiklayici
{
    public static EpostaAyiklama Ayikla(string? govde)
    {
        if (string.IsNullOrWhiteSpace(govde))
        {
            return Hata("E-posta gövdesi boş.");
        }

        string? musteri = null;
        string? email = null;
        var kalemler = new List<EpostaKalem>();

        foreach (var ham in govde.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var satir = ham.Trim();
            if (satir.Length == 0)
            {
                continue;
            }

            if (TryPrefix(satir, "Müşteri:", out var musteriMetni) || TryPrefix(satir, "Musteri:", out musteriMetni))
            {
                musteri ??= musteriMetni;
                continue;
            }

            if (TryPrefix(satir, "E-posta:", out var posta)
                || TryPrefix(satir, "Eposta:", out posta)
                || TryPrefix(satir, "Email:", out posta))
            {
                email ??= posta;
                continue;
            }

            if (TryPrefix(satir, "Kalem:", out var kalem)
                || TryPrefix(satir, "Ürün:", out kalem)
                || TryPrefix(satir, "Urun:", out kalem))
            {
                if (!TryKalem(kalem, out var ad, out var miktar))
                {
                    return Hata("Kalem satırı okunamadı: " + satir);
                }

                kalemler.Add(new EpostaKalem { UrunAdi = ad, Miktar = miktar });
            }
        }

        if (string.IsNullOrWhiteSpace(musteri))
        {
            return Hata("Müşteri satırı yok.");
        }

        if (kalemler.Count == 0)
        {
            return Hata("Kalem satırı yok.");
        }

        return new EpostaAyiklama
        {
            Gecerli = true,
            MusteriAd = musteri.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Kalemler = kalemler
        };
    }

    private static EpostaAyiklama Hata(string mesaj) => new() { Hata = mesaj };

    private static bool TryPrefix(string satir, string prefix, out string rest)
    {
        if (satir.StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase))
        {
            rest = satir[prefix.Length..].Trim();
            return rest.Length > 0;
        }

        rest = string.Empty;
        return false;
    }

    private static bool TryKalem(string metin, out string ad, out decimal miktar)
    {
        ad = string.Empty;
        miktar = 0;
        var ayirac = metin.LastIndexOf('|');
        if (ayirac < 0)
        {
            ayirac = metin.LastIndexOf(" x ", StringComparison.CurrentCultureIgnoreCase);
            if (ayirac >= 0)
            {
                ad = metin[..ayirac].Trim();
                return ad.Length > 0 && TrySayi(metin[(ayirac + 3)..], out miktar);
            }

            return false;
        }

        ad = metin[..ayirac].Trim();
        return ad.Length > 0 && TrySayi(metin[(ayirac + 1)..], out miktar);
    }

    private static bool TrySayi(string text, out decimal miktar)
    {
        text = text.Trim();
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        bool ok;
        if (text.Contains(','))
        {
            ok = decimal.TryParse(text, NumberStyles.Number, tr, out miktar);
        }
        else if (text.Contains('.'))
        {
            ok = decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out miktar);
        }
        else
        {
            ok = decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out miktar);
        }

        return ok && miktar > 0;
    }
}
