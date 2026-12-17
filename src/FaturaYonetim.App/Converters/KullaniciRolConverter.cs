using System.Globalization;
using System.Windows.Data;
using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.App.Converters;

public sealed class KullaniciRolConverter : IValueConverter
{
    public static string ToText(KullaniciRol rol) => rol switch
    {
        KullaniciRol.Admin => "Yönetici",
        KullaniciRol.Kullanici => "Kullanıcı",
        _ => rol.ToString()
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is KullaniciRol rol ? ToText(rol) : string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
