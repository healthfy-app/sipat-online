using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// A test's own database. One PostgreSQL serves the whole run and each database is a copy of one that already has every
/// migration: a server and a hundred migrations for each test took ten minutes of the suite.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private const string Model = "with_every_migration";

    // stopped by Testcontainers when the run ends
    private static readonly Lazy<Task<PostgreSqlContainer>> Server = new(StartServerAsync);

    private readonly string name;

    private TestDatabase(string name, string connectionString) => (this.name, ConnectionString) = (name, connectionString);

    public string ConnectionString { get; }

    /// <summary>With every migration, and nothing else.</summary>
    public static Task<TestDatabase> CreateAsync() => CreateAsync($"TEMPLATE {Model}");

    /// <summary>With nothing at all, as the first start of a new server finds it.</summary>
    public static Task<TestDatabase> CreateEmptyAsync() => CreateAsync("TEMPLATE template0");

    public async ValueTask DisposeAsync() => await RunAsync(await Server.Value, $"DROP DATABASE IF EXISTS {name} WITH (FORCE)");

    private static async Task<TestDatabase> CreateAsync(string source)
    {
        var server = await Server.Value;
        var name = $"test_{Guid.NewGuid():N}";
        await RunAsync(server, $"CREATE DATABASE {name} {source}");
        return new TestDatabase(name, To(server, name));
    }

    private static async Task<PostgreSqlContainer> StartServerAsync()
    {
        // nothing here outlives the run, so nothing waits for the disk; and every test running at the same time connects here
        var server = new PostgreSqlBuilder("postgres:16-alpine")
            .WithCommand("-c", "fsync=off", "-c", "synchronous_commit=off", "-c", "full_page_writes=off", "-c", "max_connections=500").Build();
        await server.StartAsync();
        await RunAsync(server, $"CREATE DATABASE {Model}");
        // without a pool: a database with someone connected to it cannot be copied
        await using var db = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(new NpgsqlConnectionStringBuilder(To(server, Model)) { Pooling = false }.ConnectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName)).Options);
        await db.Database.MigrateAsync();
        return server;
    }

    private static string To(PostgreSqlContainer server, string database) =>
        new NpgsqlConnectionStringBuilder(server.GetConnectionString()) { Database = database }.ConnectionString;

    private static async Task RunAsync(PostgreSqlContainer server, string command)
    {
        await using var connection = new NpgsqlConnection(server.GetConnectionString());
        await connection.OpenAsync();
        await using var run = new NpgsqlCommand(command, connection);
        await run.ExecuteNonQueryAsync();
    }
}
