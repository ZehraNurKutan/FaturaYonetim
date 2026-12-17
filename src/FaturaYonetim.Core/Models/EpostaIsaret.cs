namespace FaturaYonetim.Core.Models;

public class EpostaIsaret
{
    public int Id { get; set; }
    public string MessageId { get; set; } = string.Empty;
    public DateTime Tarih { get; set; } = DateTime.Now;
    public bool Basarili { get; set; }
    public string Ozet { get; set; } = string.Empty;
}
