namespace FaturaYonetim.Data;

public static class DatabasePaths
{
    public const string FileName = "fatura.db";

    public static string GetFolder()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FaturaYonetim");

        Directory.CreateDirectory(folder);
        return folder;
    }

    public static string GetDatabasePath() => Path.Combine(GetFolder(), FileName);

    public static string GetConnectionString() => $"Data Source={GetDatabasePath()}";
}
