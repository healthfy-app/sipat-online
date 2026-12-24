using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking of a company as one person sees it, once it is open to them.</summary>
public sealed class RankingReading(IRankingBoards boards, IRankingFaces faces)
{
    /// <summary>The first ones, who show their character.</summary>
    private const int Podium = 3;

    /// <param name="viewer">Who is looking; none for the operation, which plays in no company.</param>
    public async Task<ParticipantRanking> ReadAsync(
        Guid companyId, Guid? viewer, RankingSettings settings, RankingAsked asked, CancellationToken cancellationToken)
    {
        var period = RankingPeriod.Of(asked.Period);
        var board = await boards.GetAsync(companyId, period, cancellationToken);
        var me = viewer is null ? null : board.Players.FirstOrDefault(player => player.Id == viewer);
        var view = RankingView.Of(asked, settings, period, me);
        var head = RankingHead.Of(view, settings, board);
        return view.By == RankingBy.People
            ? await PeopleAsync(companyId, board, view, head, asked.First, cancellationToken)
            : Groups(board, view, head, asked.First);
    }

    private static GroupRanking Groups(RankingBoard board, RankingView view, RankingHead head, int first)
    {
        var groups = view.By == RankingBy.Unit
            ? RankingOrder.RankUnits(board.Players, board)
            : RankingOrder.RankSectors(board.Players.Where(view.Shows), board);
        var mine = view.Me is { } me ? groups.FirstOrDefault(group => group.Has(me, board)) : null;
        return new GroupRanking(head, groups.Count, groups.Count > 0 ? groups[0].Average : 0, mine, RankingWindow.Around(groups, mine?.Position, first));
    }

    private async Task<PeopleRanking> PeopleAsync(
        Guid companyId, RankingBoard board, RankingView view, RankingHead head, int first, CancellationToken cancellationToken)
    {
        // the whole company is already in order; a part of it is put in order here
        var whole = view.Scope == RankingScope.All;
        var within = whole ? board.Players : [.. board.Players.Where(view.Shows)];
        var ranked = whole ? board.Ranked : RankingOrder.Rank(within);
        var place = ranked.FirstOrDefault(item => view.IsMe(item.Player));
        var shown = RankingWindow.Around(ranked, place?.Position, first);

        var pictures = await faces.PicturesAsync(companyId,
            [.. shown.Where(item => view.ShowsFaceOf(item.Player)).Select(item => item.Player.Id)], cancellationToken);
        // the characters shown: the participant's own, beside the ranking, and the ones of the podium
        var podium = shown.Where(item => item.Position <= Podium).Select(item => item.Player.Id);
        var avatars = await faces.AvatarsAsync(companyId, [.. (view.Me is { } me ? podium.Append(me.Id) : podium).Distinct()], cancellationToken);

        return new PeopleRanking(head, ranked.Count, within.Count, Card(view, ranked, place, avatars),
            [.. shown.Select(item => new ShownPlayer(item.Position, view.NameOf(item.Player), board.UnitName(item.Player.UnitId),
                board.SectorName(item.Player.SectorId), item.Player.Points, item.Player.Stars, pictures.GetValueOrDefault(item.Player.Id),
                item.Position <= Podium ? avatars.GetValueOrDefault(item.Player.Id) : null, view.IsMe(item.Player)))]);
    }

    /// <summary>The card of who is looking, with who is right ahead of them.</summary>
    private static RankingCard? Card(
        RankingView view, IReadOnlyList<RankedPlayer> ranked, RankedPlayer? place, IReadOnlyDictionary<Guid, string> avatars)
    {
        if (view.Me is not { } me) return null;
        var ahead = place is { Position: > 1 } ? ranked[place.Position - 2].Player : null;
        return new RankingCard(place?.Position, me.Points, me.Stars, me.Games, avatars.GetValueOrDefault(me.Id),
            ahead is null ? null : new PlayerAhead(view.NameOf(ahead), ahead.Points));
    }
}
