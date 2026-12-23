using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Adapters;

/// <summary>The trainings that are out, read across companies and kept to the ones asked about.</summary>
public sealed class PublishedTrainings(PlatformDbContext db) : IPublishedTrainings
{
    public async Task<IReadOnlyList<PublishedTraining>> OfAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
        await db.SipatEvents.AsNoTracking().AcrossCompanies().InScope(CompanyScope.Of(companyIds))
            .Where(item => item.Status == SipatEventStatus.Published)
            .OrderByDescending(item => item.StartsAt).ThenBy(item => item.Id)
            .Select(item => new PublishedTraining(item.Id, item.TenantId, item.Title, item.StartsAt, item.EndsAt))
            .ToListAsync(cancellationToken);
}
