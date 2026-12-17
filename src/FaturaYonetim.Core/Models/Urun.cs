namespace FaturaYonetim.Core.Models;

public class Urun
{
    public int Id { get; set; }
    public string UrunAdi { get; set; } = string.Empty;
    public string Birim { get; set; } = "Adet";
    public decimal BirimFiyat { get; set; }
    public decimal KDVOrani { get; set; } = 20m;
    public decimal StokMiktari { get; set; }
    public decimal KritikStokSeviyesi { get; set; } = 5m;

    public ICollection<SiparisKalemi> SiparisKalemleri { get; set; } = new List<SiparisKalemi>();

    public bool StokKritik => StokMiktari <= KritikStokSeviyesi;
}
