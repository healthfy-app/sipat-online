using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// Places who signed up with the coordinators of their unit and gives them the trainings already live. A failure is only
/// logged.
/// </summary>
public sealed class LearningSignupArrival(PlatformDbContext db, ITrainingDelivery delivery, ILogger<LearningSignupArrival> logger) : ISignupArrival
{
    public async Task ArrivedAsync(TenantId tenant, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            await PlacedSectorLinks.LinkPlacedAsync(db, tenant.Value, cancellationToken);
            // someone who arrives while a training is live starts with its days already there
            await delivery.JoinedAsync(tenant.Value, [userId], cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // the account is there; the participant's home gives the days on the first visit
            logger.LogWarning(exception, "The trainings of a person who signed up could not be given yet");
            db.ChangeTracker.Clear();
        }
    }
}
