using System.Globalization;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FaturaYonetim.WinForms;

internal static class FaturaPdf
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static void Yaz(Fatura fatura, string yol)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10));
                page.Header().Text($"FATURA  {fatura.FaturaNo}").FontSize(20).SemiBold();
                page.Content().Column(col =>
                {
                    col.Item().Text($"Tarih: {fatura.FaturaTarihi:dd.MM.yyyy}");
                    col.Item().Text($"Müşteri: {fatura.Siparis.Musteri.TamAd}");
                    col.Item().PaddingTop(12).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn();
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });
                        table.Header(h =>
                        {
                            h.Cell().Text("Ürün").SemiBold();
                            h.Cell().AlignRight().Text("Miktar").SemiBold();
                            h.Cell().AlignRight().Text("KDV").SemiBold();
                            h.Cell().AlignRight().Text("Tutar").SemiBold();
                        });
                        foreach (var kalem in fatura.Siparis.Kalemler)
                        {
                            table.Cell().Text(kalem.Urun?.UrunAdi ?? "");
                            table.Cell().AlignRight().Text(kalem.Miktar.ToString("0.##", Tr));
                            table.Cell().AlignRight().Text((kalem.Urun?.KDVOrani ?? 0).ToString("0", Tr) + "%");
                            table.Cell().AlignRight().Text(kalem.AraToplam.ToString("N2", Tr));
                        }
                    });
                    col.Item().PaddingTop(12).AlignRight().Text($"Ara toplam: {fatura.ToplamTutar.ToString("N2", Tr)} TL");
                    col.Item().AlignRight().Text($"KDV: {fatura.KDVTutari.ToString("N2", Tr)} TL");
                    col.Item().AlignRight().Text($"Genel toplam: {fatura.GenelToplam.ToString("N2", Tr)} TL").SemiBold();
                    col.Item().PaddingTop(8).Text("Ödeme: " + Odeme(fatura.OdemeDurumu));
                });
            });
        }).GeneratePdf(yol);
    }

    private static string Odeme(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Odendi => "Ödendi",
        OdemeDurumu.Kismi => "Kısmi",
        _ => "Bekliyor"
    };
}
