using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who administrates the company decides what its participants see of the ranking. It answers the settings as they were kept.</summary>
public sealed class SaveRankingSettings(ITenantContext tenant, IRankingSettingsStore settings) : IUseCase<SaveRankingSettingsCommand, RankingSettings>
{
    public async Task<Result<RankingSettings>> HandleAsync(SaveRankingSettingsCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var kept = command.Settings.Tidied();
        await settings.SaveAsync(company.Value, kept, cancellationToken);
        return Result<RankingSettings>.Success(kept);
    }
}
