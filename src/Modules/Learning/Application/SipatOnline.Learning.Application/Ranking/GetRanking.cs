using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The games ranking of the company as the participant asking sees it, with their own card.</summary>
public sealed class GetRanking(ITenantContext tenant, ICurrentActor actor, ICompanyReach reach, IRankingSettingsStore settings, RankingReading ranking)
    : IUseCase<GetRankingQuery, ParticipantRanking>
{
    public async Task<Result<ParticipantRanking>> HandleAsync(GetRankingQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company || !Guid.TryParse(actor.UserId, out var me)) return RankingErrors.CompanyRequired;

        var standing = await settings.GetAsync(company.Value, cancellationToken);
        // a plan without games has no ranking, for anyone; who administrates the whole company sees it even while it is closed to the participants
        var open = standing.InPlan && (standing.Settings.Visible || (await reach.CurrentAsync(cancellationToken)).WholeCompany);
        return Result<ParticipantRanking>.Success(open
            ? await ranking.ReadAsync(company.Value, me, standing.Settings, query.Asked, cancellationToken)
            : new ClosedRanking());
    }
}
