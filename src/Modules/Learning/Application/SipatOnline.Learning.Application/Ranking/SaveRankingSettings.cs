using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who administrates the company decides what its participants see of the ranking. It answers the settings as they were kept.</summary>
public sealed class SaveRankingSettings(ITenantContext tenant, IRankingSettingsStore settings, AuditedChange changes, AuditLines lines)
    : IUseCase<SaveRankingSettingsCommand, RankingSettings>
{
    public async Task<Result<RankingSettings>> HandleAsync(SaveRankingSettingsCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var kept = command.Settings.Tidied();
        var told = await changes.RunAsync(
            async token =>
            {
                var before = (await settings.GetAsync(company.Value, token)).Settings;
                await settings.SaveAsync(company.Value, kept, token);
                return Result<string>.Success(RankingWords.Changed(before, kept));
            },
            changed => changed.Length == 0 ? [] : [lines.Here("learning.ranking.settings_changed", "tenant", company.Value, changed)],
            cancellationToken);
        return told.Map(_ => kept);
    }
}
