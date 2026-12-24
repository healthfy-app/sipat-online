using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments and the likes of a training leave with it; what is kept as evidence stays.</summary>
public sealed class TrainingTraces(PlatformDbContext db) : ITrainingTraces
{
    public async Task EraseAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken)
    {
        await db.DeleteThreadsAsync(db.VideoComments.OfCompany(companyId).Where(item => item.SipatEventId == trainingId), cancellationToken);
        await db.VideoLikes.OfCompany(companyId).Where(item => item.SipatEventId == trainingId).ExecuteDeleteAsync(cancellationToken);
    }
}
