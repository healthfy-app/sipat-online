namespace SipatOnline.Learning.Domain.Games;

public sealed record GameModule(
    Guid Id,
    string Title,
    GamificationGameType GameType,
    IReadOnlyList<GameQuestion> Questions,
    DateTimeOffset CreatedAt,
    GameContent? Content = null,
    Guid? TenantId = null,
    // the points made in this game count for the company's ranking
    bool CountsForRanking = false,
    // a game made before the levels existed is a medium one, which plays as it always did
    GameDifficulty Difficulty = GameDifficulty.Medium,
    // who made it; a coordinator changes only the company's games they made
    Guid? CreatedBy = null);
