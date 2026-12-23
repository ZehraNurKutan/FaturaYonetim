using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.Core.Rules;

/// <summary>
/// Ödeme durumuna göre kalan tutarı ve açıklamayı üretir.
/// Alt sınıflar aynı sözleşmeyi farklı biçimde uygular (çok biçimlilik).
/// </summary>
public abstract class OdemeKurali
{
    public abstract OdemeDurumu Durum { get; }
    public abstract string Aciklama { get; }

    public abstract decimal KalanTutar(decimal genelToplam);

    public static OdemeKurali Olustur(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Odendi => new OdenmisKural(),
        OdemeDurumu.Kismi => new KismiKural(),
        _ => new BekleyenKural()
    };
}

public sealed class BekleyenKural : OdemeKurali
{
    public override OdemeDurumu Durum => OdemeDurumu.Bekliyor;
    public override string Aciklama => "Tahsilat bekleniyor. Kalan tutar faturanın tamamıdır.";
    public override decimal KalanTutar(decimal genelToplam) => genelToplam;
}

public sealed class KismiKural : OdemeKurali
{
    public override OdemeDurumu Durum => OdemeDurumu.Kismi;
    public override string Aciklama => "Kısmi ödeme işaretli. Ödenen tutar ayrıca tutulmadığı için kalan tutar hesaplanamaz.";
    public override decimal KalanTutar(decimal genelToplam) => genelToplam;
}

public sealed class OdenmisKural : OdemeKurali
{
    public override OdemeDurumu Durum => OdemeDurumu.Odendi;
    public override string Aciklama => "Fatura ödendi. Kalan tutar yoktur.";
    public override decimal KalanTutar(decimal genelToplam) => 0m;
}
