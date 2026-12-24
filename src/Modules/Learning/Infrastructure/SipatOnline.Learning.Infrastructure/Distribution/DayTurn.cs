using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>
/// Whose turn it is on a day a company already has. An answer to a game is kept by the game's place, and a video started by
/// its lesson, and both change with the day: many people answer and start at the same time, and whoever changes the day
/// waits for them and they for the change. It lasts until the end of the transaction, and no row is touched for it.
/// </summary>
internal static class DayTurn
{
    /// <summary>To answer a game, or start a video: the day stays as it is meanwhile.</summary>
    public static Task OfParticipantAsync(PlatformDbContext db, Guid trackId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock_shared(hashtextextended({Key(trackId)}, 0))", cancellationToken);

    /// <summary>To change these days: always in the same order, whoever asks, so that two changes never wait for each other.</summary>
    public static async Task OfChangeAsync(PlatformDbContext db, IEnumerable<Guid> trackIds, CancellationToken cancellationToken)
    {
        foreach (var trackId in trackIds.Order())
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({Key(trackId)}, 0))", cancellationToken);
    }

    private static string Key(Guid trackId) => $"sipat.day:{trackId:D}";
}
