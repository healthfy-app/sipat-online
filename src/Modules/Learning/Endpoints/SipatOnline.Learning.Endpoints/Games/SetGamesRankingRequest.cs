namespace SipatOnline.Learning.Endpoints.Games;

public sealed record SetGamesRankingRequest(IReadOnlyList<Guid>? Ids, bool Counts);
