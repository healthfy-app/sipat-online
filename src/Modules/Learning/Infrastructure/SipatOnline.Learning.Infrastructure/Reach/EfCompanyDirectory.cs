using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Infrastructure.Reach;

public sealed class EfCompanyDirectory(PlatformDbContext db) : ICompanyDirectory
{
    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken)
    {
        var wanted = companyIds.Distinct().ToArray();
        return wanted.Length == 0 ||
            await TenantKinds.Companies(db.Tenants).CountAsync(tenant => wanted.Contains(tenant.Id), cancellationToken) == wanted.Length;
    }

    public Task<bool> IsActiveAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AnyAsync(tenant => tenant.Id == companyId && tenant.IsActive, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
        companyIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Tenants.Where(tenant => companyIds.Contains(tenant.Id)).NamesAsync(cancellationToken);
}
