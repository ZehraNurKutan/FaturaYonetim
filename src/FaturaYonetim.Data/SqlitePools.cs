using Microsoft.Data.Sqlite;

namespace FaturaYonetim.Data;

public static class SqlitePools
{
    public static void Clear() => SqliteConnection.ClearAllPools();
}
