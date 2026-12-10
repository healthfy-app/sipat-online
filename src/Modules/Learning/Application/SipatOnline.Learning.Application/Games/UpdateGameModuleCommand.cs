using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <param name="CountsForRanking">Not said, it stays as it is; so does the difficulty.</param>
public sealed record UpdateGameModuleCommand(Guid ModuleId, GameDefinition Game, bool? CountsForRanking = null, GameDifficulty? Difficulty = null);
