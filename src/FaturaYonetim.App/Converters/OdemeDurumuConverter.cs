using System.Globalization;
using System.Windows.Data;
using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.App.Converters;

public sealed class OdemeDurumuConverter : IValueConverter
{
    public static string ToText(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Odendi => "Ödendi",
        OdemeDurumu.Kismi => "Kısmi",
        OdemeDurumu.Bekliyor => "Bekliyor",
        _ => durum.ToString()
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is OdemeDurumu durum ? ToText(durum) : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
