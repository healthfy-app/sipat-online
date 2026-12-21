using Microsoft.Extensions.Logging;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// Places who signed up with the coordinators of their unit and gives them the trainings already live, by Learning's
/// distribution until Learning publishes its contract (phase 3d, ADR 0002). A failure is only logged.
/// </summary>
public sealed class LearningSignupArrival(PlatformDbContext db, AssignmentDelivery distribution, ILogger<LearningSignupArrival> logger) : ISignupArrival
{
    public async Task ArrivedAsync(Guid tenant, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            await PlacedSectorLinks.LinkPlacedAsync(db, tenant, cancellationToken);
            // someone who arrives while a training is live starts with its days already there
            await distribution.EnsureAssignmentsAsync(tenant, [userId], cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // the account is there; the participant's home gives the days on the first visit
            logger.LogWarning(exception, "The trainings of a person who signed up could not be given yet");
            db.ChangeTracker.Clear();
        }
    }
}
