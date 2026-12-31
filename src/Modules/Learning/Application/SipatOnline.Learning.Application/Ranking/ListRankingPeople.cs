using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who is behind a number of the company's ranking. They come from the board the number was counted on.</summary>
public sealed class ListRankingPeople(ITenantContext tenant, IRankingBoards boards) : IUseCase<ListRankingPeopleQuery, Page<CountedPerson>>
{
    public async Task<Result<Page<CountedPerson>>> HandleAsync(ListRankingPeopleQuery query, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { } company) return RankingErrors.CompanyRequired;

        var board = await boards.GetAsync(company.Value, RankingPeriod.Of(query.Period), cancellationToken);
        var (words, list) = (query.List.Words, query.List);
        var counted = board.Within(query.Scope, query.SectorId)
            .Where(player => RankingHeadcount.Counts(query.Headcount, player) && (words is null || Portuguese.Finds(player.Name, words)));
        var people = RankingListOrder.Put(RankingOrder.Dispute(counted), player => player, board, list.OrderOr(RankingListOrder.ByPosition));
        return Result<Page<CountedPerson>>.Success(list.Page.Cut(people, player => CountedPerson.Of(player, board)));
    }
}
