using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfProfileRulesStore(PlatformDbContext db) : IProfileRulesStore
{
    public async Task<bool> PutAsync(Guid tenant, ProfileRules rules, CancellationToken cancellationToken)
    {
        var row = await db.CompanyProfileRules.OfCompany(tenant).SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            row = new CompanyProfileRulesEntity { TenantId = tenant };
            db.CompanyProfileRules.Add(row);
        }

        row.RequireRegistration = rules.RequireRegistration;
        row.RequireEmail = rules.RequireEmail;
        row.RequirePhone = rules.RequirePhone;
        row.RequireUnit = rules.RequireUnit;
        row.RequireSector = rules.RequireSector;
        return db.Entry(row).State is EntityState.Added or EntityState.Modified;
    }
}
