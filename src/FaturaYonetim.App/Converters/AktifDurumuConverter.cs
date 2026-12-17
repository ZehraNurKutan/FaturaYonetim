using System.Globalization;
using System.Windows.Data;

namespace FaturaYonetim.App.Converters;

public sealed class AktifDurumuConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is true ? "Aktif" : "Pasif";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
