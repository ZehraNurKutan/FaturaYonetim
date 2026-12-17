using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.Core.Models;

public class TedarikSiparis
{
    public int Id { get; set; }
    public int UrunId { get; set; }
    public decimal Miktar { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? TeslimTarihi { get; set; }
    public TedarikDurumu Durum { get; set; } = TedarikDurumu.Beklemede;
    public string Not { get; set; } = string.Empty;

    public Urun Urun { get; set; } = null!;
}
