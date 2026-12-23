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
            ? await PeopleAsync(companyId, board, view, head, settings.FirstNameOnly, asked.First, cancellationToken)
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
        Guid companyId, RankingBoard board, RankingView view, RankingHead head, bool firstNameOnly, int first, CancellationToken cancellationToken)
    {
        // the whole company is already in order; a part of it is put in order here
        var whole = view.Scope == RankingScope.All;
        var within = whole ? board.Players : [.. board.Players.Where(view.Shows)];
        var ranked = whole ? board.Ranked : RankingOrder.Rank(within);
        var me = view.Me;
        var place = ranked.FirstOrDefault(item => item.Player.Id == me?.Id);
        var shown = RankingWindow.Around(ranked, place?.Position, first);

        // where the company shows only first names, a face would say the rest: each one sees only their own
        var pictures = await faces.PicturesAsync(companyId,
            [.. shown.Select(item => item.Player.Id).Where(id => !firstNameOnly || id == me?.Id)], cancellationToken);
        // the characters shown: the participant's own, beside the ranking, and the ones of the podium
        var podium = shown.Where(item => item.Position <= Podium).Select(item => item.Player.Id);
        var avatars = await faces.AvatarsAsync(companyId, [.. (me is null ? podium : podium.Append(me.Id)).Distinct()], cancellationToken);

        string Name(RankingPlayer player) => firstNameOnly && player.Id != me?.Id ? player.FirstName : player.Name;
        var ahead = place is { Position: > 1 } ? ranked[place.Position - 2].Player : null;
        return new PeopleRanking(head, ranked.Count, within.Count,
            me is null ? null : new RankingCard(place?.Position, me.Points, me.Stars, me.Games, avatars.GetValueOrDefault(me.Id),
                ahead is null ? null : new PlayerAhead(Name(ahead), ahead.Points)),
            [.. shown.Select(item => new ShownPlayer(item.Position, Name(item.Player), board.UnitName(item.Player.UnitId),
                board.SectorName(item.Player.SectorId), item.Player.Points, item.Player.Stars, pictures.GetValueOrDefault(item.Player.Id),
                item.Position <= Podium ? avatars.GetValueOrDefault(item.Player.Id) : null, item.Player.Id == me?.Id))]);
    }
}
