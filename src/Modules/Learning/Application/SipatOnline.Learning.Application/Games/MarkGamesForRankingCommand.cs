namespace SipatOnline.Learning.Application.Games;

public sealed record MarkGamesForRankingCommand(IReadOnlyCollection<Guid>? ModuleIds, bool Counts);
