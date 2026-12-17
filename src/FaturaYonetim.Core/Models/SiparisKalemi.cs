namespace FaturaYonetim.Core.Models;

public class SiparisKalemi
{
    public int Id { get; set; }
    public int SiparisId { get; set; }
    public int UrunId { get; set; }
    public decimal Miktar { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal AraToplam { get; set; }

    public Siparis Siparis { get; set; } = null!;
    public Urun Urun { get; set; } = null!;
}
