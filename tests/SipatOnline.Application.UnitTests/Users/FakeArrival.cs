using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>Who the live trainings were told of, one entry for each time they were told.</summary>
internal sealed class FakeArrival : IParticipantArrival
{
    public List<IReadOnlyCollection<UserId>> Told { get; } = [];

    public Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken)
    {
        Told.Add(userIds);
        return Task.CompletedTask;
    }
}
