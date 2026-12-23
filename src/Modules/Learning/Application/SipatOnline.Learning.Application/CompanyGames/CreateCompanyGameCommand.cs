using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

public sealed record CreateCompanyGameCommand(GameDefinition Game, bool CountsForRanking, GameDifficulty Difficulty);
