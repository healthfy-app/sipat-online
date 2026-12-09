using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>What else happens when someone joins the company: the trainings already live reach them at once.</summary>
public interface IParticipantArrival
{
    Task ArrivedAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken);
}
