using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Playback;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>
/// A playback session is good for a while, and there is one row each time someone opens a video. The old ones go
/// (<see cref="PlaybackOptions.OldSessionsKeptFor"/>), a batch at a time, so a long backlog does not hold the table in one statement.
/// </summary>
public sealed class PlaybackRetention(PlatformDbContext db, PlaybackOptions options) : IRetention
{
    private const int Batch = 5_000;

    public string Subject => "playback sessions";

    public async Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var before = now - options.OldSessionsKeptFor;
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
