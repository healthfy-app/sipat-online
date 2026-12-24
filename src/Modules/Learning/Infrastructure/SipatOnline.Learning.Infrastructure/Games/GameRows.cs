using System.Text.Json;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.Games;

/// <summary>A game between its row and the domain: its questions and the rest of its content are kept as JSON, and read and written whole.</summary>
internal static class GameRows
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static GameModule ToDomain(this GameModuleEntity row) => new(
        row.Id,
        row.Title,
        (GamificationGameType)row.GameType,
        JsonSerializer.Deserialize<GameQuestion[]>(row.QuestionsJson, Json) ?? [],
        row.CreatedAt,
        row.ContentJson is null ? null : JsonSerializer.Deserialize<GameContent>(row.ContentJson, Json),
        row.TenantId,
        row.CountsForRanking,
        (GameDifficulty)row.Difficulty,
        row.CreatedBy,
        row.NextQuestionNumber);

    /// <summary>What may change of a game. Whose it is, who made it and when are written only once.</summary>
    public static void Take(this GameModuleEntity row, GameModule module)
    {
        row.Title = module.Title;
        row.GameType = (int)module.GameType;
        row.QuestionsJson = JsonSerializer.Serialize(module.Questions, Json);
        row.ContentJson = module.Content is null ? null : JsonSerializer.Serialize(module.Content, Json);
        row.NextQuestionNumber = module.NextNumber;
        row.CountsForRanking = module.CountsForRanking;
        row.Difficulty = (int)module.Difficulty;
    }
}
