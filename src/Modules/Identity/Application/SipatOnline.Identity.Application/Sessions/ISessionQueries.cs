using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>What the session reads of whoever signed in.</summary>
public interface ISessionQueries
{
    /// <summary>The account with this id, of a company or of none; null when there is none.</summary>
    Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The company's account with this login; null when there is none.</summary>
    Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken);

    /// <summary>The units this person coordinates in the company.</summary>
    Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);
}
