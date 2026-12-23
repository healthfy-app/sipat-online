using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the desk reads about who waits, and what it checks them against.</summary>
public interface ISignupQueueQueries
{
    Task<SignupPulse> PulseAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>
    /// Who waits, of the scope, in the order they came; by one link, and whose name or registration has the term, when given.
    /// <paramref name="take"/> null: all of them, from <paramref name="offset"/>. <c>Total</c>: how many match, page or not.
    /// </summary>
    Task<(int Total, IReadOnlyList<SignupQueueRow> Rows)> PendingAsync(TenantId tenant, PeopleScope scope, Guid? linkId, string? term, int offset, int? take,
        CancellationToken cancellationToken);

    Task<bool> HasRosterAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>The door of the login page, when it is in the table.</summary>
    Task<Guid?> DoorIdAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>The names of these units and sectors of the company.</summary>
    Task<SignupPlaceNames> PlaceNamesAsync(TenantId tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken);

    /// <summary>The picture of someone waiting, of the scope; of any company when <paramref name="tenant"/> is null (the operation).</summary>
    Task<byte[]?> PictureAsync(Guid requestId, TenantId? tenant, PeopleScope scope, CancellationToken cancellationToken);

    Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>The lines of the HR list with these registrations.</summary>
    Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);
}
