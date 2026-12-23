using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Someone let in by the signup is placed with the company's coordinators and starts with the trainings already live.
/// It never fails the signup: the account is there, and the participant's home gives the days on the first visit.
/// </summary>
public interface ISignupArrival
{
    Task ArrivedAsync(TenantId tenant, Guid userId, CancellationToken cancellationToken);
}
