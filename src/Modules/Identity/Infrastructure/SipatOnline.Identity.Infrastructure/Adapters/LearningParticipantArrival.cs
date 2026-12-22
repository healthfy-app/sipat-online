using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// Someone who arrives while a SIPAT is live starts with its days already there. Calls Learning's distribution until
/// Learning publishes its contract (phase 3d, ADR 0002).
/// </summary>
public sealed class LearningParticipantArrival(AssignmentDelivery distribution) : IParticipantArrival
{
    public async Task ArrivedAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) =>
        await distribution.EnsureAssignmentsAsync(tenantId.Value, userId.Value, cancellationToken);

    public async Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken) =>
        await distribution.EnsureAssignmentsAsync(tenantId.Value, userIds.Select(userId => userId.Value).ToArray(), cancellationToken);
}
