using System.Text.RegularExpressions;
using ASM_System.Infrastructure.DbContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Tests;

[CollectionDefinition("SqlServerDb")]
public class SqlServerDbCollection : ICollectionFixture<TestDbFixture>;

public class TestDbFixture : IAsyncLifetime
{
    private const string Server = @".\SQLEXPRESS04";
    private const string TestDbName = "AMS_Test";

    public string ConnectionString =>
        $"Server={Server};Database={TestDbName};Trusted_Connection=True;TrustServerCertificate=True;";

    private static string MasterConnectionString =>
        $"Server={Server};Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new AppDbContext(options);
    }

    public async Task InitializeAsync()
    {
        // Uses local SQL Server test database (override via environment variable if needed).
        var setupSqlPath = FindFileUpwards("AMS_SQLServer_Setup_and_Seed (1).sql");

        await using (var master = new SqlConnection(MasterConnectionString))
        {
            await master.OpenAsync();
            await ExecAsync(master, $"""
                IF DB_ID(N'{TestDbName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{TestDbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{TestDbName}];
                END
                """);
        }

        var setupScript = (await File.ReadAllTextAsync(setupSqlPath))
            .Replace("AMS_Development", TestDbName, StringComparison.Ordinal);
        await RunBatchesAsync(MasterConnectionString, setupScript);

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task RunBatchesAsync(string connStr, string sql)
    {
        var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();
        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (trimmed.Length == 0) continue;
            await ExecAsync(conn, trimmed);
        }
    }

    private static async Task ExecAsync(SqlConnection conn, string sql)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = 60;
        await cmd.ExecuteNonQueryAsync();
    }

    private static string FindFileUpwards(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var direct = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(direct)) return direct;
            dir = dir.Parent;
        }

        throw new FileNotFoundException($"Could not locate '{relativePath}' upwards from {AppContext.BaseDirectory}.");
    }
}
