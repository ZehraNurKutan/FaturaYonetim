using FaturaYonetim.Services.Dtos;

namespace FaturaYonetim.Services.Interfaces;

public interface IOtomasyonAyarService
{
    OtomasyonAyar Yukle();
    void Kaydet(OtomasyonAyar ayar);
}
