using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>
/// The operation, entered in a company as its administrator, sees the ranking as the company's people see it: with no card
/// of its own (it plays in no company), and even while the ranking is closed to them.
/// </summary>
public sealed class PreviewRanking(ITenantContext tenant, IRankingSettingsStore settings, RankingReading ranking)
    : IUseCase<PreviewRankingQuery, ParticipantRanking>
{
    public async Task<Result<ParticipantRanking>> HandleAsync(PreviewRankingQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var standing = await settings.GetAsync(company.Value, cancellationToken);
        return Result<ParticipantRanking>.Success(standing.InPlan
            ? await ranking.ReadAsync(company.Value, viewer: null, standing.Settings, query.Asked, cancellationToken)
            : new ClosedRanking());
    }
}
