using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>
/// A playback session is good for a while and was never deleted: one row each time someone opens a video. The ones out of
/// date for a day go, a batch at a time, so a long backlog does not hold the table in one statement.
/// </summary>
public sealed class PlaybackRetention(PlatformDbContext db) : IRetention
{
    private const int DaysKept = 1;
    private const int Batch = 5_000;

    public string Subject => "playback sessions";

    public async Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var before = now.AddDays(-DaysKept);
        var total = 0;
        int gone;
        do
        {
            gone = await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM learning."PlaybackGrants" WHERE "Id" IN
                    (SELECT "Id" FROM learning."PlaybackGrants" WHERE "ExpiresAt" < {before} LIMIT {Batch})
                """, cancellationToken);
            total += gone;
        }
        while (gone == Batch);
        return total;
    }
}
