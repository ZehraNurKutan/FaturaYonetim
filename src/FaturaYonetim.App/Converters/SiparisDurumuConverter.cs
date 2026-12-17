using System.Globalization;
using System.Windows.Data;
using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.App.Converters;

public sealed class SiparisDurumuConverter : IValueConverter
{
    public static string ToText(SiparisDurumu durum) => durum switch
    {
        SiparisDurumu.Beklemede => "Beklemede",
        SiparisDurumu.Onaylandi => "Onaylandı",
        SiparisDurumu.Kargoda => "Kargoda",
        SiparisDurumu.Tamamlandi => "Tamamlandı",
        SiparisDurumu.Iptal => "İptal",
        _ => durum.ToString()
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is SiparisDurumu durum ? ToText(durum) : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
