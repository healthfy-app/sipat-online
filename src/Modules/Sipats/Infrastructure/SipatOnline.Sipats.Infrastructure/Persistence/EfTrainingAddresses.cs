using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Sipats.Application.TrainingLinks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Persistence;

public sealed class EfTrainingAddresses(PlatformDbContext db) : ITrainingAddresses
{
    public Task<string?> CompanyKeyAsync(Guid sipatEventId, CancellationToken cancellationToken) =>
        (from training in db.SipatEvents.AsNoTracking()
         join company in db.Tenants.AsNoTracking() on training.TenantId equals company.Id
         where training.Id == sipatEventId && company.IsActive && training.Status == SipatEventStatus.Published
         select company.Key).SingleOrDefaultAsync(cancellationToken);
}
