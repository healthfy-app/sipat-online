using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Auditing;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>The one database of the platform: its context, what is saved together, the history of who did what, and how it starts.</summary>
internal static class DatabaseServices
{
    private const string ConnectionName = "SipatOnline";

    /// <summary>How many statements each connection keeps ready: the ones of the pages people open all day fit in it.</summary>
    private const int ReadyStatements = 120;

    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        // the connection string is the same for the whole life of the process: built once, not on every request's scope
        string? prepared = null;
        services.AddDbContext<PlatformDbContext>((provider, options) =>
        {
            prepared ??= Prepare(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName));
            options.UseNpgsql(prepared, npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName))
                .AddInterceptors(provider.GetRequiredService<AfterCommit>());
        });
        services.AddScoped<AfterCommit>();
        services.AddScoped<IApplicationUnitOfWork, EfApplicationUnitOfWork>();
        services.AddScoped<IAuditTrail, EfAuditTrail>();
        services.AddScoped<AuditedChange>();
        services.AddScoped<AuditLines>();
        services.AddScoped<DatabaseInitializer>();
        return services;
    }

    private static string Prepare(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionName} must be configured with User Secrets or an environment variable.");
        }

        // The same statements run all day: from the fifth time on, the connection keeps each one read and planned.
        // Nothing here changes a session (every lock and setting is of its transaction), so a connection goes back to the
        // pool as it is; resetting it was one more command for each query.
        var builder = new NpgsqlConnectionStringBuilder(connectionString) { NoResetOnClose = true };
        if (builder.MaxAutoPrepare == 0) builder.MaxAutoPrepare = ReadyStatements;
        // PostgreSQL JIT adds ~250 ms to small catalog queries with join plans.
        if (string.IsNullOrWhiteSpace(builder.Options)) builder.Options = "-c jit=off";
        return builder.ConnectionString;
    }
}
