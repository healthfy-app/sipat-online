using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;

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
        var comments = db.VideoComments.AsNoTracking().InScope(scope);
        var roots = comments.Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null);
        var written = await roots.GroupBy(item => item.TenantId).Select(group => new { group.Key, Count = group.Count(), Last = group.Max(item => item.SentAt) })
            .ToDictionaryAsync(item => item.Key, cancellationToken);
        var questions = await roots.Unanswered(db).GroupBy(item => item.TenantId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);
        var reported = await comments.Where(item => db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null))
            .GroupBy(item => item.TenantId).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);

        return companies.Select(company =>
        {
            var enabled = company.IsActive && !company.CommentsDisabled && CompanyCapabilities.Of(company.Plan).Comments;
            var said = written.GetValueOrDefault(company.Id);
            // with the comments off nobody waits for an answer: the same rule as the number in the company's menu; and a
            // company that is not active cannot be opened, so nothing of it is left waiting for ever
            return new CompanyComments(company.Id, company.Name, company.IsActive, enabled, said?.Count ?? 0,
                enabled ? questions.GetValueOrDefault(company.Id) : 0, company.IsActive ? reported.GetValueOrDefault(company.Id) : 0, said?.Last);
        }).ToArray();
    }
}
