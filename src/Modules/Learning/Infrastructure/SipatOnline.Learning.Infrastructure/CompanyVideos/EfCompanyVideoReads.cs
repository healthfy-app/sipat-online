using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Infrastructure.Reach;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

public sealed class EfCompanyVideoReads(PlatformDbContext db, TrainingReach trainings) : ICompanyVideoReads
{
    public async Task<IReadOnlyList<PlatformCourseVideo>> ListAsync(Guid companyId, CancellationToken cancellationToken) =>
        (await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.OwnerTenantId == companyId && video.Status != VideoRows.Uploading)
            .OrderByDescending(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken))
        .Select(video => video.ToDomain()).ToArray();

    public async Task<ILookup<Guid, CompanyVideoTraining>> TrainingsWithAsync(
        Guid companyId, IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken)
    {
        var seen = await trainings.VisibleAsync(db.SipatEvents.AsNoTracking().OfCompany(companyId), cancellationToken);
        var uses = await (from link in db.PlatformCourseVideoLinks.AsNoTracking()
                          join sipat in seen on link.CourseId equals sipat.CourseId
                          where videoIds.Contains(link.VideoId)
                          orderby sipat.StartsAt descending, sipat.Id
                          select new { link.VideoId, sipat.Id, sipat.Title, sipat.StartsAt, sipat.EndsAt }).ToListAsync(cancellationToken);
        return uses.ToLookup(use => use.VideoId, use => new CompanyVideoTraining(use.Id, use.Title, use.StartsAt, use.EndsAt));
    }
}
