using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// What else happens when people join the company, or come back to it: the trainings already live reach them at once. It
/// only adds what is missing: what they had stays, and what was taken from them on purpose is not given back.
/// </summary>
public interface IParticipantArrival
{
    Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken);
}
