using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What the company lets its participants see of the ranking, for who administrates it.</summary>
public sealed class GetRankingSettings(ITenantContext tenant, IRankingSettingsStore settings) : IUseCase<GetRankingSettingsQuery, RankingSettings>
{
    public async Task<Result<RankingSettings>> HandleAsync(GetRankingSettingsQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;
        return Result<RankingSettings>.Success((await settings.GetAsync(company.Value, cancellationToken)).Settings);
    }
}
