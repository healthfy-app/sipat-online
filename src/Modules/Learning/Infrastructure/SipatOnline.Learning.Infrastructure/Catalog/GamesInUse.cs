using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>
/// The games a training is about to hold, kept from being deleted until the end of the transaction. Deleting a game takes
/// it out of every training: asked for only as the training's rows are written, the save and the deletion could end up
/// waiting for each other.
/// </summary>
internal static class GamesInUse
{
    /// <summary>The ones still there. One deleted a moment ago is left out, as the deletion would have done.</summary>
    public static async Task<IReadOnlySet<Guid>> HoldAsync(PlatformDbContext db, IEnumerable<Guid> gameIds, CancellationToken cancellationToken)
    {
        Guid[] ids = [.. gameIds.Distinct()];
        if (ids.Length == 0) return new HashSet<Guid>();
        return (await db.Database.SqlQuery<Guid>(
            $"""SELECT "Id" AS "Value" FROM learning."GameModules" WHERE "Id" = ANY({ids}) ORDER BY "Id" FOR KEY SHARE""").ToListAsync(cancellationToken))
            .ToHashSet();
    }
}
