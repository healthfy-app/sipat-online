using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>Places who was let in at the desk with the coordinators of their unit and gives them the trainings already live.</summary>
public sealed class LearningSignupAdmissions(PlatformDbContext db, ITrainingDelivery delivery) : ISignupAdmissions
{
    public async Task AdmittedAsync(Guid tenant, IReadOnlyList<Guid> userIds, CancellationToken cancellationToken)
    {
        await PlacedSectorLinks.LinkPlacedAsync(db, tenant, cancellationToken);
        // people who arrive while a training is live start with its days already there
        await delivery.JoinedAsync(tenant, userIds, cancellationToken);
    }
}
