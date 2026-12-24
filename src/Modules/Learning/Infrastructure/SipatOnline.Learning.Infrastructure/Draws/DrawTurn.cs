using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>
/// Whose turn it is on the draws of a training, until the end of the transaction. No row is held, so nobody watching or
/// taking part waits: only another change to the draws of this training does, or the training being deleted with them.
/// </summary>
internal static class DrawTurn
{
    public static Task OfTrainingAsync(PlatformDbContext db, Guid sipatEventId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({$"sipat.draws:{sipatEventId:D}"}, 0))", cancellationToken);
}
