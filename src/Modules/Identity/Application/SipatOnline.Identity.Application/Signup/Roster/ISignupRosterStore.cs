using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>The HR list of a company. Nothing is saved before <see cref="SaveAsync"/>.</summary>
public interface ISignupRosterStore
{
    Task<SignupRosterPage> PageAsync(TenantId tenant, string? search, bool missingOnly, int offset, int pageSize, CancellationToken cancellationToken);

    Task<SignupRosterBook> BookAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>Lines changed and lines added, for the next save.</summary>
    void Stage(TenantId tenant, IReadOnlyList<SignupRosterEntry> changed, IReadOnlyList<SignupRosterEntry> added, DateTimeOffset now);

    /// <summary>Takes a line out on the next save; false when it is not on the list.</summary>
    Task<bool> RemoveLineAsync(TenantId tenant, Guid lineId, CancellationToken cancellationToken);

    /// <summary>Empties the list at once, inside the transaction of whoever asks.</summary>
    Task<int> ClearAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>False when someone else was saving the list; then nothing of this stays.</summary>
    Task<bool> SaveAsync(CancellationToken cancellationToken);
}
