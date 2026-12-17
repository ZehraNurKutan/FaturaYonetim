namespace FaturaYonetim.Services.Dtos;

public sealed record HareketSatiri(
    int Id,
    string Baslik,
    string Alt,
    DateTime Tarih,
    decimal Tutar,
    string Durum);

public sealed record KritikStokSatiri(
    int Id,
    string UrunAdi,
    string Birim,
    decimal StokMiktari,
    decimal KritikSeviye);

public sealed record CiroNoktasi(DateTime Tarih, decimal Tutar, int Adet);

public sealed record UrunSatisSatiri(int UrunId, string UrunAdi, decimal Miktar, decimal Tutar);

public sealed record MusteriCiroSatiri(int MusteriId, string MusteriAdi, int SiparisAdedi, decimal Tutar);

public sealed class DashboardOzet
{
    public int BugunSiparisAdedi { get; init; }
    public decimal BugunCiro { get; init; }
    public int BekleyenFaturaAdedi { get; init; }
    public decimal BekleyenFaturaTutari { get; init; }
    public int AcikSiparisAdedi { get; init; }
    public int KritikStokAdedi { get; init; }
    public int ToplamMusteri { get; init; }
    public int ToplamUrun { get; init; }
    public IReadOnlyList<HareketSatiri> SonSiparisler { get; init; } = [];
    public IReadOnlyList<HareketSatiri> SonFaturalar { get; init; } = [];
    public IReadOnlyList<KritikStokSatiri> KritikStoklar { get; init; } = [];
}

public sealed class SatisRaporu
{
    public DateTime Baslangic { get; init; }
    public DateTime Bitis { get; init; }
    public bool AylikGrup { get; init; }
    public int SiparisAdedi { get; init; }
    public decimal SiparisCiro { get; init; }
    public int FaturaAdedi { get; init; }
    public decimal FaturaCiro { get; init; }
    public decimal TahsilEdilen { get; init; }
    public decimal BekleyenTahsilat { get; init; }
    public IReadOnlyList<CiroNoktasi> CiroSerisi { get; init; } = [];
    public IReadOnlyList<UrunSatisSatiri> EnCokSatanlar { get; init; } = [];
    public IReadOnlyList<MusteriCiroSatiri> MusteriCiro { get; init; } = [];
}
