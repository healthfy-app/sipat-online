using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Tenancy;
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

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
        companyIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Tenants.AsNoTracking().Where(tenant => companyIds.Contains(tenant.Id))
                .ToDictionaryAsync(tenant => tenant.Id, tenant => tenant.Name, cancellationToken);
}
