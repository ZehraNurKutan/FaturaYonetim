using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.Core.Models;

public class Fatura
{
    public int Id { get; set; }
    public int SiparisId { get; set; }
    public string FaturaNo { get; set; } = string.Empty;
    public DateTime FaturaTarihi { get; set; } = DateTime.Now;
    public decimal ToplamTutar { get; set; }
    public decimal KDVTutari { get; set; }
    public decimal GenelToplam { get; set; }
    public OdemeDurumu OdemeDurumu { get; set; } = OdemeDurumu.Bekliyor;

    public Siparis Siparis { get; set; } = null!;
}
