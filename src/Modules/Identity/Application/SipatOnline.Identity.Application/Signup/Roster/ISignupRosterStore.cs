using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>The HR list of a company. Each change is saved at once, in the transaction of whoever asks.</summary>
public interface ISignupRosterStore
{
    /// <summary>A stretch of the list: who has not come in yet (<paramref name="missing"/>), who has (false), or everyone (null).</summary>
    Task<SignupRosterPage> PageAsync(TenantId tenant, string? search, bool? missing, int offset, int pageSize, CancellationToken cancellationToken);

    Task<SignupRosterBook> BookAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>Saves the lines a sheet changes and the ones it adds; false when someone else was saving the list.</summary>
    Task<bool> ApplyAsync(TenantId tenant, SignupRosterChanges changes, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Takes a line out; false when it is not on the list.</summary>
    Task<bool> RemoveLineAsync(TenantId tenant, Guid lineId, CancellationToken cancellationToken);

    /// <summary>Empties the list, and says how many lines it had.</summary>
    Task<int> ClearAsync(TenantId tenant, CancellationToken cancellationToken);
}
