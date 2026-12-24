using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Desk;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the desk reads about who waits.</summary>
public interface ISignupQueueQueries
{
    Task<SignupPulse> PulseAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>A page of who waits, in the order they came, and how many match in all.</summary>
    Task<(int Total, IReadOnlyList<SignupQueueRow> Rows)> PendingAsync(TenantId tenant, SignupSearch search, int offset, int take, CancellationToken cancellationToken);

    Task<bool> HasRosterAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>The door of the login page, when it is in the table.</summary>
    Task<Guid?> DoorIdAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>The names of these units and sectors of the company.</summary>
    Task<SignupPlaceNames> PlaceNamesAsync(TenantId tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken);

    /// <summary>The picture of someone waiting, of the scope; of any company when <paramref name="tenant"/> is null (the operation).</summary>
    Task<byte[]?> PictureAsync(Guid requestId, TenantId? tenant, PeopleScope scope, CancellationToken cancellationToken);
}
