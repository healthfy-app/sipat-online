using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What the desk of the signup reads: the company, its links and door, who waits by each, and its HR list.</summary>
public interface ISignupDeskQueries
{
    Task<SignupCompanyFace> CompanyAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The links of the company, the newest first, without the door of the login page.</summary>
    Task<IReadOnlyList<SignupLinkRecord>> LinksAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>How many wait by each link, of who said they are of the units of the scope.</summary>
    Task<IReadOnlyList<SignupLinkWaiting>> WaitingByLinkAsync(Guid tenant, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>The door of the login page as it is, or as it would come when nobody touched it yet.</summary>
    Task<SignupLinkRecord> DoorAsync(Guid tenant, DateTimeOffset now, CancellationToken cancellationToken);

    Task<SignupRosterCount> RosterCountAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>How many people the company has, as its plan counts them.</summary>
    Task<int> PeopleAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>How many wait by one link.</summary>
    Task<int> WaitingAsync(Guid linkId, CancellationToken cancellationToken);

    Task<int?> MaxPeopleAsync(Guid tenant, CancellationToken cancellationToken);
}
