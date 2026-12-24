using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Counts as the desk of each company does, one query for all of them: a company with nothing written is there with zeros.</summary>
public sealed class CompanyCommentsReport(PlatformDbContext db) : ICompanyCommentsReport
{
    public async Task<IReadOnlyList<CompanyComments>> ReadAsync(CompanyScope scope, CancellationToken cancellationToken)
    {
        // every company is read as the operation reads them, and every query keeps to the companies of the scope
        using var across = db.AcrossCompanies();
        var companies = await db.Tenants.Companies().AsNoTracking().Where(company => scope.Companies == null || scope.Companies.Contains(company.Id)).OrderBy(company => company.Name)
            .Select(company => new { company.Id, company.Name, company.IsActive, company.Plan, company.CommentsDisabled }).ToListAsync(cancellationToken);
        var written = await db.VideoComments.AsNoTracking().InScope(scope).Standing(db).GroupBy(item => item.Comment.TenantId).Select(group => new
        {
            group.Key,
            InSight = group.Count(item => item.InSight),
            Waiting = group.Count(item => item.Waiting),
            Reported = group.Count(item => item.Reported),
            Last = group.Max(item => item.InSight ? (DateTimeOffset?)item.Comment.SentAt : null)
        }).ToDictionaryAsync(item => item.Key, cancellationToken);

        return companies.Select(company =>
        {
            var enabled = company.IsActive && !company.CommentsDisabled && CompanyCapabilities.Of(company.Plan).Comments;
            var said = written.GetValueOrDefault(company.Id);
            // with the comments off nobody waits for an answer: the same rule as the number in the company's menu; and a
            // company that is not active cannot be opened, so nothing of it is left waiting for ever
            return new CompanyComments(company.Id, company.Name, company.IsActive, enabled, said?.InSight ?? 0,
                enabled && said is not null ? said.Waiting : 0, company.IsActive && said is not null ? said.Reported : 0, said?.Last);
        }).ToArray();
    }
}
