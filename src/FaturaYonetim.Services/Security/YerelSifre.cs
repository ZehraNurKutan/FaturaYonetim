using System.Security.Cryptography;
using System.Text;

namespace FaturaYonetim.Services.Security;

internal static class YerelSifre
{
    public static string Gizle(string duz)
    {
        if (string.IsNullOrEmpty(duz))
        {
            return string.Empty;
        }

        var koruma = ProtectedData.Protect(Encoding.UTF8.GetBytes(duz), null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(koruma);
    }

    public static string Ac(string sakli)
    {
        if (string.IsNullOrWhiteSpace(sakli))
        {
            return string.Empty;
        }

        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(sakli), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (CryptographicException)
        {
            return string.Empty;
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }
}
