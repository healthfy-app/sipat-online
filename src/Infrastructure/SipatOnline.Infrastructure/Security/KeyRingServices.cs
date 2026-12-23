using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Infrastructure.Security;

/// <summary>The keys that seal the sessions and the links. They live in the database, so every instance (and every restart) reads the same ring.</summary>
internal static class KeyRingServices
{
    /// <summary>The name the keys are made under: with another one, no session and no link given before is read any more.</summary>
    public const string ApplicationName = "SipatOnline";

    public static IServiceCollection AddKeyRing(this IServiceCollection services)
    {
        services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<PlatformDbContext>();
        return services.AddScoped<IDatabaseSeed, DataProtectionKeySeed>();
    }
}
