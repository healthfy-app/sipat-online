using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who administrates the company decides what its participants see of the ranking. It answers the settings as they were kept.</summary>
public sealed class SaveRankingSettings(
    ITenantContext tenant, LearningActor actor, IRankingSettingsStore settings, AuditedChange changes, TimeProvider clock)
    : IUseCase<SaveRankingSettingsCommand, RankingSettings>
{
    public async Task<Result<RankingSettings>> HandleAsync(SaveRankingSettingsCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var kept = command.Settings.Tidied();
        return await changes.RunAsync(
            async token =>
            {
                await settings.SaveAsync(company.Value, kept, token);
                return Result<RankingSettings>.Success(kept);
            },
            _ => new AuditRecord(
                actor.AdministratorId, company, "learning.ranking.settings_changed", "tenant", company.Value.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
    }
}
