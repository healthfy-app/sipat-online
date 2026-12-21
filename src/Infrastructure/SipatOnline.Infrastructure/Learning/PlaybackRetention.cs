using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// A playback session is good for half an hour and was never deleted: one row each time someone opens a video. The ones
/// out of date for a day go, a batch at a time, so a long backlog does not hold the table in one statement.
/// </summary>
public static class PlaybackRetention
{
    private const int DaysKept = 1;
    private const int Batch = 5_000;

    public static async Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var before = now.AddDays(-DaysKept);
        var total = 0;
        int gone;
        do
        {
            gone = await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM learning."PlaybackGrants" WHERE "Id" IN
                    (SELECT "Id" FROM learning."PlaybackGrants" WHERE "ExpiresAt" < {before} LIMIT {Batch})
                """, token);
            total += gone;
        }
        while (gone == Batch);
        return total;
    }
}
