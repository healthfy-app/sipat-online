using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Team;

/// <summary>Who coordinates which unit of a company. What it gives and takes is saved with <see cref="SaveAsync"/>.</summary>
public interface ICoordinationStore
{
    /// <summary>The units someone coordinates now, kept to be taken by <see cref="TakeAsync"/>.</summary>
    Task<IReadOnlyList<Guid>> CoordinatedAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The units of the company that are in use.</summary>
    Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken);

    /// <summary>Which of these people already coordinate which units.</summary>
    Task<IReadOnlySet<(Guid UserId, Guid UnitId)>> LinksAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    void Give(TenantId tenantId, Guid userId, Guid unitId, Guid? givenBy);

    Task TakeAsync(TenantId tenantId, Guid userId, IReadOnlyCollection<Guid> unitIds, CancellationToken cancellationToken);

    /// <summary>The sessions that still say someone coordinates end.</summary>
    Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>The units someone coordinates, by name.</summary>
    Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);
}
