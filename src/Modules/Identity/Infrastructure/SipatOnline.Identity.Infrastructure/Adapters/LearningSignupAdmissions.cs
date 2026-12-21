using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// Places who was let in at the desk with the coordinators of their unit and gives them the trainings already live, by
/// Learning's distribution until Learning publishes its contract (phase 3d, ADR 0002).
/// </summary>
public sealed class LearningSignupAdmissions(PlatformDbContext db, AssignmentDelivery distribution) : ISignupAdmissions
{
    public async Task AdmittedAsync(Guid tenant, IReadOnlyList<Guid> userIds, CancellationToken cancellationToken)
    {
        await PlacedSectorLinks.LinkPlacedAsync(db, tenant, cancellationToken);
        // people who arrive while a training is live start with its days already there
        await distribution.EnsureAssignmentsAsync(tenant, userIds, cancellationToken);
    }
}
