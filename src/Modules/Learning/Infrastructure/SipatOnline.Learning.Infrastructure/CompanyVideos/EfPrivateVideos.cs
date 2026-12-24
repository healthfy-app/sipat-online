using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

/// <summary>What is private to the other companies, asked on purpose so that it stays hidden from this one: only the ids come back.</summary>
public sealed class EfPrivateVideos(PlatformDbContext db) : IPrivateVideos
{
    public async Task<IReadOnlySet<Guid>> HiddenFromAsync(Guid companyId, bool withItsOwn, CancellationToken cancellationToken) =>
        (await Hidden(companyId, withItsOwn).ToListAsync(cancellationToken)).ToHashSet();

    public Task<bool> IsHiddenFromAsync(Guid companyId, bool withItsOwn, Guid videoId, CancellationToken cancellationToken) =>
        Hidden(companyId, withItsOwn).AnyAsync(id => id == videoId, cancellationToken);

    private IQueryable<Guid> Hidden(Guid companyId, bool withItsOwn)
    {
        var own = db.CompanyVideos.OfCompany(companyId);
        var madePrivate = db.CompanyVideos.AcrossCompanies().Where(row => !own.Any(mine => mine.VideoId == row.VideoId)).Select(row => row.VideoId);
        var sent = db.PlatformCourseVideos.AcrossCompanies()
            .Where(video => video.OwnerTenantId != null && (video.OwnerTenantId != companyId || withItsOwn)).Select(video => video.Id);
        return madePrivate.Union(sent);
    }
}
