using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Who was let in at the desk is placed with the coordinators of their unit and starts with the trainings already live.</summary>
public interface ISignupAdmissions
{
    Task AdmittedAsync(TenantId tenant, IReadOnlyList<Guid> userIds, CancellationToken cancellationToken);
}
