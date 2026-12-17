using FaturaYonetim.Core.Models;

namespace FaturaYonetim.App.Services;

public interface IFaturaPdfService
{
    void Export(Fatura fatura, string filePath);
}
