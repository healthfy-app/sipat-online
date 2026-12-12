using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <param name="OwnerTenantId">The company a game of its own belongs to; none for the operation's library.</param>
public sealed record CreateGameModuleCommand(
    GameDefinition Game,
    Guid? OwnerTenantId = null,
    bool CountsForRanking = false,
    GameDifficulty Difficulty = GameDifficulty.Medium);
