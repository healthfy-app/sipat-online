using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>The settings of the ranking, kept with the company.</summary>
public sealed class EfRankingSettingsStore(PlatformDbContext db) : IRankingSettingsStore
{
    public async Task<RankingStanding> GetAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new { item.RankingHidden, item.RankingGroupsHidden, item.RankingFirstNameOnly, item.RankingPrize, item.Plan })
            .SingleAsync(cancellationToken);
        return new RankingStanding(
            new RankingSettings(!company.RankingHidden, !company.RankingGroupsHidden, company.RankingFirstNameOnly, company.RankingPrize),
            CompanyCapabilities.Of(company.Plan).Quizzes);
    }

    public async Task SaveAsync(Guid companyId, RankingSettings settings, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.SingleAsync(item => item.Id == companyId, cancellationToken);
        company.RankingHidden = !settings.Visible;
        company.RankingGroupsHidden = !settings.ShowGroups;
        company.RankingFirstNameOnly = settings.FirstNameOnly;
        company.RankingPrize = settings.Prize;
        await db.SaveChangesAsync(cancellationToken);
    }
}
