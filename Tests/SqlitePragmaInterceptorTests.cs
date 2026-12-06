using Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests;

public sealed class SqlitePragmaInterceptorTests
{
    [Fact]
    public async Task ConnectionOpened_AppliesRecommendedWalAndConcurrencyPragmas()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"preciffica-wal-test-{Guid.NewGuid():N}.db");
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = tempDbPath,
            Pooling = false
        }.ToString();

        try
        {
            var options = new DbContextOptionsBuilder<DataContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(new SqlitePragmaInterceptor())
                .Options;

            await using (var setupContext = new DataContext(options))
            {
                await setupContext.Database.EnsureCreatedAsync();
                await setupContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            }

            await using var verifyContext = new DataContext(options);
            await verifyContext.Database.OpenConnectionAsync();
            var conn = verifyContext.Database.GetDbConnection();

            await using var journalCmd = conn.CreateCommand();
            journalCmd.CommandText = "PRAGMA journal_mode;";
            var journalMode = (await journalCmd.ExecuteScalarAsync())?.ToString();

            await using var syncCmd = conn.CreateCommand();
            syncCmd.CommandText = "PRAGMA synchronous;";
            var synchronous = Convert.ToInt32(await syncCmd.ExecuteScalarAsync());

            await using var timeoutCmd = conn.CreateCommand();
            timeoutCmd.CommandText = "PRAGMA busy_timeout;";
            var busyTimeout = Convert.ToInt32(await timeoutCmd.ExecuteScalarAsync());

            await using var fkCmd = conn.CreateCommand();
            fkCmd.CommandText = "PRAGMA foreign_keys;";
            var foreignKeys = Convert.ToInt32(await fkCmd.ExecuteScalarAsync());

            Assert.Equal("wal", journalMode?.ToLowerInvariant());
            Assert.Equal(1, synchronous); // 1 = NORMAL
            Assert.Equal(5000, busyTimeout);
            Assert.Equal(1, foreignKeys);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var file = tempDbPath + suffix;
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}
