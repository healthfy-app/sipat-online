using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>What is not said about the ranking and the level stays as it is.</summary>
public sealed record UpdateCompanyGameCommand(Guid ModuleId, GameDefinition Game, bool? CountsForRanking, GameDifficulty? Difficulty);
