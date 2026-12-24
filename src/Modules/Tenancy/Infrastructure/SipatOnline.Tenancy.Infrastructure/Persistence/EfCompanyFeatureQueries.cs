using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyFeatureQueries(PlatformDbContext db) : ICompanyFeatureQueries
{
    public async Task<CompanyFeatures?> FindAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new { item.Id, item.Plan, item.ChatEnabled, item.HelpDisabled, item.CommentsDisabled, item.RankingHidden, item.Avatar3dDisabled, item.DrawEnabled })
            .SingleOrDefaultAsync(cancellationToken);
        return company is null ? null : new CompanyFeatures(company.Id, CompanyCapabilities.PlanOf(company.Plan).ToString(), company.ChatEnabled, !company.HelpDisabled,
            !company.CommentsDisabled, !company.RankingHidden, !company.Avatar3dDisabled, company.DrawEnabled);
    }
}
