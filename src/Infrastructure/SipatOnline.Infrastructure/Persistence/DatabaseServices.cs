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

        // PostgreSQL JIT adds ~250 ms to small catalog queries with join plans.
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.Options)) builder.Options = "-c jit=off";
        return builder.ConnectionString;
    }
}
