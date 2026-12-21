using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the desk reads about who waits, and what it checks them against.</summary>
public interface ISignupQueueQueries
{
    Task<SignupPulse> PulseAsync(Guid tenant, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>Who waits, of the scope, in the order they came; by one link, and whose name or registration has the term, when given.</summary>
    Task<IReadOnlyList<SignupQueueRow>> PendingAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, CancellationToken cancellationToken);

    /// <summary>How many <see cref="PendingAsync"/> would bring.</summary>
    Task<int> PendingCountAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, CancellationToken cancellationToken);

    /// <summary>One page of <see cref="PendingAsync"/>, in the same order.</summary>
    Task<IReadOnlyList<SignupQueueRow>> PendingPageAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, int offset, int take,
        CancellationToken cancellationToken);

    Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The door of the login page, when it is in the table.</summary>
    Task<Guid?> DoorIdAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The names of these units and sectors of the company.</summary>
    Task<SignupPlaceNames> PlaceNamesAsync(Guid tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken);

    /// <summary>The picture of someone waiting, of the scope; of any company when <paramref name="tenant"/> is null (the operation).</summary>
    Task<byte[]?> PictureAsync(Guid requestId, Guid? tenant, PeopleScope scope, CancellationToken cancellationToken);

    Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The lines of the HR list with these registrations.</summary>
    Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(Guid tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);
}
