using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

/// <summary>What is private to the other companies, asked on purpose so that it stays hidden from this one: only the ids come back.</summary>
public sealed class EfPrivateVideos(PlatformDbContext db) : IPrivateVideos
{
    public async Task<IReadOnlySet<Guid>> HiddenFromAsync(Guid companyId, bool withItsOwn, CancellationToken cancellationToken)
    {
        var own = db.CompanyVideos.OfCompany(companyId);
        var hidden = (await db.CompanyVideos.AsNoTracking().AcrossCompanies()
            .Where(row => !own.Any(mine => mine.VideoId == row.VideoId))
            .Select(row => row.VideoId).Distinct().ToListAsync(cancellationToken)).ToHashSet();
        hidden.UnionWith(await db.PlatformCourseVideos.AsNoTracking().AcrossCompanies()
            .Where(video => video.OwnerTenantId != null && (video.OwnerTenantId != companyId || withItsOwn))
            .Select(video => video.Id).ToListAsync(cancellationToken));
        return hidden;
    }
}
