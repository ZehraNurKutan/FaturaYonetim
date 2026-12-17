namespace FaturaYonetim.Core.Models;

public class OtomasyonKaydi
{
    public int Id { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
    public string Tur { get; set; } = string.Empty;
    public string Mesaj { get; set; } = string.Empty;
}
