using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The name of the company's training follows its content's, written at once in the transaction open.</summary>
public sealed class EfCourseTrainingTitles(PlatformDbContext db) : ICourseTrainingTitles
{
    public Task FollowAsync(Guid courseId, string title, CancellationToken cancellationToken) =>
        db.SipatEvents.Where(sipat => sipat.CourseId == courseId && sipat.Title != title)
            .ExecuteUpdateAsync(set => set.SetProperty(sipat => sipat.Title, title), cancellationToken);
}
