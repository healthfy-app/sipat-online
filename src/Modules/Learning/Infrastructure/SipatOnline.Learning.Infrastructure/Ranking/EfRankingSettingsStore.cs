using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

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

    public Task SaveAsync(Guid companyId, RankingSettings settings, CancellationToken cancellationToken) =>
        db.Tenants.Where(item => item.Id == companyId).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.RankingHidden, !settings.Visible)
            .SetProperty(item => item.RankingGroupsHidden, !settings.ShowGroups)
            .SetProperty(item => item.RankingFirstNameOnly, settings.FirstNameOnly)
            .SetProperty(item => item.RankingPrize, settings.Prize), cancellationToken);
}
