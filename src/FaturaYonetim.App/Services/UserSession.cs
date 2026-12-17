using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;

namespace FaturaYonetim.App.Services;

public sealed class UserSession
{
    public int Id { get; private set; }
    public string KullaniciAdi { get; private set; } = string.Empty;
    public string AdSoyad { get; private set; } = string.Empty;
    public KullaniciRol Rol { get; private set; }
    public bool IsAuthenticated { get; private set; }

    public string GorunenAd => string.IsNullOrWhiteSpace(AdSoyad) ? KullaniciAdi : AdSoyad;

    public string RolMetni => Rol == KullaniciRol.Admin ? "Yönetici" : "Kullanıcı";

    public event EventHandler? Changed;

    public void SignIn(Kullanici kullanici)
    {
        Id = kullanici.Id;
        KullaniciAdi = kullanici.KullaniciAdi;
        AdSoyad = kullanici.AdSoyad;
        Rol = kullanici.Rol;
        IsAuthenticated = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Refresh(Kullanici kullanici)
    {
        if (!IsAuthenticated || kullanici.Id != Id)
        {
            return;
        }

        SignIn(kullanici);
    }

    public void SignOut()
    {
        Id = 0;
        KullaniciAdi = string.Empty;
        AdSoyad = string.Empty;
        Rol = KullaniciRol.Kullanici;
        IsAuthenticated = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
