namespace FaturaYonetim.Core.Models;

public class Musteri
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string SoyadUnvan { get; set; } = string.Empty;
    public string? TelNo { get; set; }
    public string? Email { get; set; }
    public string? Adres { get; set; }
    public string? VergiNo { get; set; }
    public string? VergiDairesi { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public ICollection<Siparis> Siparisler { get; set; } = new List<Siparis>();

    public string TamAd => string.Join(" ", new[] { Ad, SoyadUnvan }.Where(x => !string.IsNullOrWhiteSpace(x)));
}
