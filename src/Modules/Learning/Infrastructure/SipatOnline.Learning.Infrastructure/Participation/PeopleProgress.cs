using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Participation;

public sealed class PeopleProgress(PlatformDbContext db) : IPeopleProgress
{
    public async Task<TrainingTally> OfPersonAsync(Guid personId, CancellationToken cancellationToken) => new(
        await db.LearningProgress.AsNoTracking().CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.LearningActivityOutcomes.AsNoTracking().CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.ParticipationCertificates.AsNoTracking().CountAsync(item => item.ParticipantId == personId, cancellationToken));
}
