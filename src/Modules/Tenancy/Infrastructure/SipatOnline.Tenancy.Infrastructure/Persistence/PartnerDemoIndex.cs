using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The index that keeps one demonstration per partner (migration AddPartnerDemoIndex). A save it refuses is answered as
/// <see cref="PartnerErrors.DemoExists"/>, never as an error of the server.
/// </summary>
internal static class PartnerDemoIndex
{
    public const string Name = "IX_Tenants_PartnerDemo";

    /// <summary>Saves, and turns the refusal of this index into the partner's error; any other failure goes up as it was.</summary>
    public static async Task<Result<bool>> SaveAsync(Func<Task> save)
    {
        try
        {
            await save();
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: Name
        })
        {
            // nothing of the refused save is kept, the audit line queued for it included: a later save of the request must not
            // write it; a transaction around it is undone by its caller
            var pending = exception.Entries.FirstOrDefault()?.Context.ChangeTracker.Entries()
                .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList() ?? [.. exception.Entries];
            foreach (var entry in pending) entry.State = EntityState.Detached;
            return Result<bool>.Failure(PartnerErrors.DemoExists);
        }
    }
}
