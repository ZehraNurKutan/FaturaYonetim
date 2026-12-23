using FaturaYonetim.Data;
using FaturaYonetim.Services.Dtos;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Services.Implementations;

public class YedekService : IYedekService
{
    private static readonly byte[] SqliteHeader = "SQLite format 3\0"u8.ToArray();

    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public YedekService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public YedekBilgi GetBilgi()
    {
        var yol = DatabasePaths.GetDatabasePath();
        var info = new FileInfo(yol);
        var wal = new FileInfo(yol + "-wal");
        var boyut = info.Exists ? info.Length : 0;
        if (wal.Exists)
        {
            boyut += wal.Length;
        }

        DateTime? son = info.Exists ? info.LastWriteTime : null;
        if (wal.Exists && (son is null || wal.LastWriteTime > son))
        {
            son = wal.LastWriteTime;
        }

        return new YedekBilgi
        {
            Yol = yol,
            DosyaVar = info.Exists,
            Boyut = boyut,
            SonDegisiklik = son
        };
    }

    public async Task YedekAlAsync(string hedefYol, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(hedefYol))
        {
            throw new InvalidOperationException("Yedek dosya yolu boş.");
        }

        var klasor = Path.GetDirectoryName(hedefYol);
        if (!string.IsNullOrWhiteSpace(klasor))
        {
            Directory.CreateDirectory(klasor);
        }

        if (File.Exists(hedefYol))
        {
            File.Delete(hedefYol);
        }

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var escaped = hedefYol.Replace("'", "''", StringComparison.Ordinal);
        var sql = "VACUUM INTO '" + escaped + "'";
        await db.Database.ExecuteSqlRawAsync(sql, cancellationToken: cancellationToken);

        if (!File.Exists(hedefYol))
        {
            throw new InvalidOperationException("Yedek dosyası oluşturulamadı.");
        }
    }

    public async Task<string> GeriYukleAsync(string kaynakYol, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(kaynakYol))
        {
            throw new InvalidOperationException("Seçilen yedek dosyası bulunamadı.");
        }

        EnsureSqlite(kaynakYol);

        var live = DatabasePaths.GetDatabasePath();
        var safety = Path.Combine(
            DatabasePaths.GetFolder(),
            $"fatura.onceki.{DateTime.Now:yyyyMMddHHmmss}.db");

        await using (var db = await _dbFactory.CreateDbContextAsync(cancellationToken))
        {
            await db.Database.ExecuteSqlRawAsync(
                "PRAGMA wal_checkpoint(TRUNCATE);",
                cancellationToken: cancellationToken);
        }

        SqlitePools.Clear();

        if (File.Exists(live))
        {
            File.Copy(live, safety, overwrite: true);
        }

        var temp = live + ".restore";
        File.Copy(kaynakYol, temp, overwrite: true);
        File.Copy(temp, live, overwrite: true);
        File.Delete(temp);

        TryDelete(live + "-wal");
        TryDelete(live + "-shm");

        return safety;
    }

    private static void EnsureSqlite(string path)
    {
        using var stream = File.OpenRead(path);
        var header = new byte[SqliteHeader.Length];
        if (stream.Read(header, 0, header.Length) != header.Length || !header.AsSpan().SequenceEqual(SqliteHeader))
        {
            throw new InvalidOperationException("Seçilen dosya geçerli bir FaturaYönetim yedeği değil.");
        }
    }

    private static void TryDelete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
