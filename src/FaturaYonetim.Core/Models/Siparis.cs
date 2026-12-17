using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.Core.Models;

public class Siparis
{
    public int Id { get; set; }
    public int MusteriId { get; set; }
    public DateTime SiparisTarihi { get; set; } = DateTime.Now;
    public DateTime? TeslimTarihi { get; set; }
    public SiparisDurumu Durum { get; set; } = SiparisDurumu.Beklemede;
    public decimal ToplamTutar { get; set; }

    public Musteri Musteri { get; set; } = null!;
    public ICollection<SiparisKalemi> Kalemler { get; set; } = new List<SiparisKalemi>();
    public Fatura? Fatura { get; set; }
}
