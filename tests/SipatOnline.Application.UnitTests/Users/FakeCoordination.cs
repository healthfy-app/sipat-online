using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>Who coordinates which unit of a company, in memory: what is given and taken stays written down for the test to read.</summary>
internal sealed class FakeCoordination : ICoordinationStore
{
    public HashSet<CoordinationLink> Links { get; } = [];
    public HashSet<Guid> ActiveUnits { get; init; } = [];
    public List<CoordinationLink> Given { get; } = [];
    public List<CoordinationLink> Taken { get; } = [];
    public List<Guid> SessionsEnded { get; } = [];

    /// <summary>What was asked, in the order it was.</summary>
    public List<string> Steps { get; } = [];

    public Task<IReadOnlySet<CoordinationLink>> LinksAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        Steps.Add("links");
        return Task.FromResult<IReadOnlySet<CoordinationLink>>(Links.Where(link => userIds.Contains(link.UserId)).ToHashSet());
    }

    public Task<IReadOnlyCollection<CoordinationLink>> OfUnitAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<CoordinationLink>>(Links.Where(link => link.UnitId == unitId).ToArray());

    public Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken)
    {
        Steps.Add("units");
        return Task.FromResult<IReadOnlySet<Guid>>(ActiveUnits);
    }

    public void Give(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, Guid? givenBy) => Given.AddRange(links);

    public Task TakeAsync(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, CancellationToken cancellationToken)
    {
        Taken.AddRange(links);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<CoordinationLink>> TakeAllAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var taken = Links.Where(link => userIds.Contains(link.UserId)).ToArray();
        Taken.AddRange(taken);
        return Task.FromResult<IReadOnlyCollection<CoordinationLink>>(taken);
    }

    public Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
    {
        SessionsEnded.Add(userId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CoordinatedUnit>>([]);
}
