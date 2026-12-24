using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The attempts in the database, so every API instance sees the same total.</summary>
public sealed class EfLoginAttemptCounter(PlatformDbContext dbContext) : ILoginAttemptCounter
{
    public async Task<int> IncrementAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken)
    {
        var counts = await dbContext.Database.SqlQuery<int>(
                $"""
                INSERT INTO identity."LoginAttemptWindows" ("Key", "WindowStart", "Count")
                VALUES ({key}, {windowStart}, 1)
                ON CONFLICT ("Key", "WindowStart") DO UPDATE SET "Count" = "LoginAttemptWindows"."Count" + 1
                RETURNING "Count" AS "Value"
                """)
            .ToListAsync(cancellationToken);
        return counts.Single();
    }

    public Task<int> CountAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken) =>
        dbContext.LoginAttemptWindows.AsNoTracking()
            .Where(window => window.Key == key && window.WindowStart == windowStart)
            .Select(window => window.Count)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<int> PurgeBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        dbContext.LoginAttemptWindows
            .Where(window => window.WindowStart < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
}
