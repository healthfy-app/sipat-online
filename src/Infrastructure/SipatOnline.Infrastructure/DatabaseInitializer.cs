using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Infrastructure;

/// <summary>Brings the database to this version: the migrations, and then what each module starts with.</summary>
public sealed class DatabaseInitializer(PlatformDbContext dbContext, IEnumerable<IDatabaseSeed> seeds)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        foreach (var seed in seeds) await seed.SeedAsync(cancellationToken);
    }
}
