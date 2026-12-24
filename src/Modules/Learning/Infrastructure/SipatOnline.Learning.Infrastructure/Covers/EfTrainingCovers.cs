using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Covers;

namespace SipatOnline.Learning.Infrastructure.Covers;

/// <summary>The cover of a training is kept with its course.</summary>
public sealed class EfTrainingCovers(PlatformDbContext db, ICourseCoverStore covers) : ITrainingCovers
{
    public async Task<PlatformCourseCover?> OfTrainingAsync(TenantId tenantId, Guid sipatId, CancellationToken token)
    {
        var courseId = await db.SipatEvents.AsNoTracking()
            .OfCompany(tenantId.Value).Where(sipat => sipat.Id == sipatId)
            .Select(sipat => (Guid?)sipat.CourseId)
            .SingleOrDefaultAsync(token);
        return courseId is { } id ? await covers.FindAsync(id, token) : null;
    }
}
