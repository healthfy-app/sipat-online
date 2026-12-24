using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>Who arrives, or comes back, while a training is live starts with its days already there.</summary>
public sealed class LearningParticipantArrival(ITrainingDelivery delivery) : IParticipantArrival
{
    public Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken) =>
        delivery.JoinedAsync(tenantId.Value, userIds.Select(userId => userId.Value).ToArray(), cancellationToken);
}
