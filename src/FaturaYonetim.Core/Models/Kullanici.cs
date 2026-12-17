using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.Core.Models;

public class Kullanici
{
    public int Id { get; set; }
    public string KullaniciAdi { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public KullaniciRol Rol { get; set; } = KullaniciRol.Kullanici;
    public bool Aktif { get; set; } = true;
}
