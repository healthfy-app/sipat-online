namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Every participant of one company in one period, already in order, with the names of its units and sectors.</summary>
public sealed record RankingBoard(IReadOnlyList<RankingPlayer> Players, IReadOnlyDictionary<Guid, string> Units,
    IReadOnlyDictionary<Guid, string> Sectors, IReadOnlyList<RankedPlayer> Ranked);
