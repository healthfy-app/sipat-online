using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>What makes a training live, for whoever gives its days and whoever counts them.</summary>
internal static class LiveTrainings
{
    /// <summary>The trainings of the company that are published and not over yet, their last day counted in Brasília: all of them, or only one.</summary>
    public static IQueryable<SipatEventEntity> LiveTrainingsOf(this PlatformDbContext db, Guid tenantId, Guid? only, DateTimeOffset now)
    {
        var endedBy = CompanyAccess.EndedBy(now);
        return db.SipatEvents.AsNoTracking().OfCompany(tenantId)
            .Where(sipat => sipat.Status == SipatEventStatus.Published && sipat.EndsAt > endedBy && (only == null || sipat.Id == only));
    }
}
