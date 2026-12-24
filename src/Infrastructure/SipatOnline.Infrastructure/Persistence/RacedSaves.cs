using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>
/// Saves that another request may beat by a moment. Whoever comes second hears false and nothing of theirs is written; any
/// other failure is a fault, and goes up to the log.
/// </summary>
public static class RacedSaves
{
    /// <summary>False: what can only be there once was already there.</summary>
    public static Task<bool> TrySaveAsync(this PlatformDbContext db, CancellationToken cancellationToken) =>
        TrySaveAsync(db, failure => failure.IsUniqueViolation(), cancellationToken);

    /// <summary>The same for rows that were read first: false also when another request changed or removed one since.</summary>
    public static Task<bool> TrySaveWhatWasReadAsync(this PlatformDbContext db, CancellationToken cancellationToken) =>
        TrySaveAsync(db, failure => failure is DbUpdateConcurrencyException || failure.IsUniqueViolation(), cancellationToken);

    private static async Task<bool> TrySaveAsync(PlatformDbContext db, Func<DbUpdateException, bool> beaten, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException failure) when (beaten(failure))
        {
            return false;
        }
    }
}
