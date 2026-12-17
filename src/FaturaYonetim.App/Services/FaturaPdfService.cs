using System.Globalization;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FaturaYonetim.App.Services;

public class FaturaPdfService : IFaturaPdfService
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly Color Brand = Color.FromRGB(0x1A, 0x5A, 0x68);

    public void Export(Fatura fatura, string filePath)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10).FontColor("#1C1916"));

                page.Header().Element(h => ComposeHeader(h, fatura));
                page.Content().Element(c => ComposeContent(c, fatura));
                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Sayfa ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf(filePath);
    }

    private static void ComposeHeader(IContainer container, Fatura fatura)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text("FATURA").FontSize(22).SemiBold().FontColor(Brand);
                    left.Item().PaddingTop(4).Text("FaturaYönetim").FontSize(11).FontColor("#534F49");
                });
                row.ConstantItem(220).AlignRight().Column(right =>
                {
                    right.Item().Text(fatura.FaturaNo).FontSize(14).SemiBold().FontColor(Brand);
                    right.Item().Text($"Tarih: {fatura.FaturaTarihi:dd.MM.yyyy}").FontColor("#534F49");
                    right.Item().Text($"Sipariş: #{fatura.SiparisId}").FontColor("#534F49");
                });
            });
            col.Item().PaddingTop(12).LineHorizontal(1).LineColor("#D4D0C8");
        });
    }

    private static void ComposeContent(IContainer container, Fatura fatura)
    {
        var musteri = fatura.Siparis.Musteri;
        container.PaddingTop(16).Column(col =>
        {
            col.Item().Text("Müşteri").SemiBold().FontColor(Brand);
            col.Item().Text(musteri.TamAd).FontSize(12);
            if (!string.IsNullOrWhiteSpace(musteri.Adres))
            {
                col.Item().Text(musteri.Adres);
            }

            var vergi = string.Join("  ", new[]
            {
                string.IsNullOrWhiteSpace(musteri.VergiDairesi) ? null : musteri.VergiDairesi,
                string.IsNullOrWhiteSpace(musteri.VergiNo) ? null : $"VN: {musteri.VergiNo}"
            }.Where(x => x is not null));
            if (!string.IsNullOrWhiteSpace(vergi))
            {
                col.Item().Text(vergi).FontColor("#534F49");
            }

            col.Item().PaddingVertical(16).Element(c => ComposeTable(c, fatura));

            col.Item().AlignRight().Width(240).Column(sum =>
            {
                sum.Item().Row(r =>
                {
                    r.RelativeItem().Text("Ara toplam");
                    r.ConstantItem(100).AlignRight().Text(fatura.ToplamTutar.ToString("N2", Tr) + " ₺");
                });
                sum.Item().Row(r =>
                {
                    r.RelativeItem().Text("KDV");
                    r.ConstantItem(100).AlignRight().Text(fatura.KDVTutari.ToString("N2", Tr) + " ₺");
                });
                sum.Item().PaddingTop(6).BorderTop(1).BorderColor(Brand).PaddingTop(6).Row(r =>
                {
                    r.RelativeItem().Text("Genel toplam").SemiBold().FontColor(Brand);
                    r.ConstantItem(100).AlignRight().Text(fatura.GenelToplam.ToString("N2", Tr) + " ₺").SemiBold().FontColor(Brand);
                });
            });

            col.Item().PaddingTop(20).Text($"Ödeme durumu: {OdemeMetni(fatura.OdemeDurumu)}").FontColor("#534F49");
        });
    }

    private static void ComposeTable(IContainer container, Fatura fatura)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(3);
                columns.ConstantColumn(50);
                columns.ConstantColumn(70);
                columns.ConstantColumn(50);
                columns.ConstantColumn(80);
            });

            table.Header(header =>
            {
                header.Cell().Element(HeaderCell).Text("Ürün");
                header.Cell().Element(HeaderCell).AlignRight().Text("Miktar");
                header.Cell().Element(HeaderCell).AlignRight().Text("Birim");
                header.Cell().Element(HeaderCell).AlignRight().Text("KDV");
                header.Cell().Element(HeaderCell).AlignRight().Text("Tutar");
            });

            foreach (var kalem in fatura.Siparis.Kalemler)
            {
                table.Cell().Element(BodyCell).Text(kalem.Urun?.UrunAdi ?? $"Ürün #{kalem.UrunId}");
                table.Cell().Element(BodyCell).AlignRight().Text(kalem.Miktar.ToString("0.##", Tr));
                table.Cell().Element(BodyCell).AlignRight().Text(kalem.BirimFiyat.ToString("N2", Tr));
                table.Cell().Element(BodyCell).AlignRight().Text((kalem.Urun?.KDVOrani ?? 0).ToString("N0", Tr) + "%");
                table.Cell().Element(BodyCell).AlignRight().Text(kalem.AraToplam.ToString("N2", Tr));
            }
        });
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container.Background(Brand).Padding(6).DefaultTextStyle(x => x.FontColor("#FFFFFF").SemiBold());
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container.BorderBottom(0.5f).BorderColor("#D4D0C8").PaddingVertical(6).PaddingHorizontal(4);
    }

    private static string OdemeMetni(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Odendi => "Ödendi",
        OdemeDurumu.Kismi => "Kısmi",
        _ => "Bekliyor"
    };
}
