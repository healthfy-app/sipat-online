using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Team;

/// <summary>
/// Who coordinates which unit of a company. What is given and taken is saved with the transaction of whoever asks, who
/// holds the company first: two people changing it at the same moment go one after the other, each over what the other left.
/// </summary>
public interface ICoordinationStore
{
    /// <summary>Which of these people coordinate which units now.</summary>
    Task<IReadOnlySet<CoordinationLink>> LinksAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Who coordinates this unit now.</summary>
    Task<IReadOnlyCollection<CoordinationLink>> OfUnitAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken);

    /// <summary>The units of the company that are in use.</summary>
    Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken);

    /// <summary>Gives these units, which these people do not have yet.</summary>
    void Give(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, Guid? givenBy);

    Task TakeAsync(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, CancellationToken cancellationToken);

    /// <summary>Takes every unit from people who lose the access or start reaching the whole company, and says which they were.</summary>
    Task<IReadOnlyCollection<CoordinationLink>> TakeAllAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>The sessions that still say someone coordinates end.</summary>
    Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The units someone coordinates, by name.</summary>
    Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);
}
