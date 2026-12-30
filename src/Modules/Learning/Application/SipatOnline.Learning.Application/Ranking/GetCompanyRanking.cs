using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The whole ranking of the company, for who administrates it.</summary>
public sealed class GetCompanyRanking(ITenantContext tenant, IRankingBoards boards) : IUseCase<GetCompanyRankingQuery, CompanyRanking>
{
    private const int PageSize = 50;

    private const int LongestPage = 200;

    public async Task<Result<CompanyRanking>> HandleAsync(GetCompanyRankingQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var board = await boards.GetAsync(company.Value, RankingPeriod.Of(query.Period), cancellationToken);
        var inScope = board.Players.Where(player => query.Scope.Includes(player.UnitId)).ToArray();
        var within = inScope.Where(player => query.SectorId is null || player.SectorId == query.SectorId).ToArray();
        // the whole company is already in order; a part of it is put in order here
        var ranked = within.Length == board.Players.Count ? board.Ranked : RankingOrder.Rank(within);
        // a column that is not of the list leaves it in the order of the dispute
        var order = RankingListOrder.ByPosition.Or(query.Sort, query.Descending) ?? RankingListOrder.ByPosition;
        var found = RankingListOrder.Put(Named(ranked, query.Search?.Trim()), board, order);
        var page = found.Skip(Math.Max(0, query.Skip ?? 0)).Take(Math.Clamp(query.Take ?? PageSize, 1, LongestPage));
        return Result<CompanyRanking>.Success(new CompanyRanking(within.Length, within.Count(player => player.HasPlayed), ranked.Count,
            within.Sum(player => player.Games), within.Sum(player => player.Stars), within.Sum(player => player.Points),
            found.Count, [.. page.Select(item => PlacedPerson.Of(item, board))],
            // the sectors of the chosen unit (or every sector, each inside its unit); a unit's place is among all of them
            RankingOrder.RankSectors(inScope, board), RankingOrder.RankUnits(board.Players, board)));
    }

    private static IReadOnlyList<RankedPlayer> Named(IReadOnlyList<RankedPlayer> ranked, string? search) =>
        string.IsNullOrEmpty(search)
            ? ranked
            : [.. ranked.Where(item => Portuguese.Finds(item.Player.Name, search))];
}
