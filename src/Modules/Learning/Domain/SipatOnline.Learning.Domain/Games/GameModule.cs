namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game of the library: the operation's, or one a company made for itself.</summary>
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
    Guid? CreatedBy = null)
{
    /// <summary>Whether a company may use it: the operation's games are for all, and a company's only for itself.</summary>
    public bool IsFor(Guid company) => TenantId is null || TenantId == company;

    /// <summary>Whether this person made it. Nobody made one whose author is not known.</summary>
    public bool IsBy(Guid? person) => person is not null && CreatedBy == person;
}
