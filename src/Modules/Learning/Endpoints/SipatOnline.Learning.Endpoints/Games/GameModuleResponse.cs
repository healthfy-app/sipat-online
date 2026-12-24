using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>A game of the library.</summary>
/// <param name="CanChange">Of a company's games: whether whoever asks may change it.</param>
public sealed record GameModuleResponse(
    Guid Id,
    string Title,
    string GameType,
    IReadOnlyList<GameQuestionDto> Questions,
    DateTimeOffset CreatedAt,
    int UsageCount,
    GameContent? Content = null,
    Guid? TenantId = null,
    string? CompanyName = null,
    bool CountsForRanking = false,
    string Difficulty = nameof(GameDifficulty.Medium),
    bool CanChange = true)
{
    /// <summary>A game just written: where it is used is not counted.</summary>
    public static GameModuleResponse From(GameModule game) => From(new LibraryGameModule(game));

    public static GameModuleResponse From(LibraryGameModule item)
    {
        // whoever changes it sends the numbers back, and the answers stay with their questions
        var game = item.Module.Numbered();
        return new(
            game.Id,
            game.Title,
            game.GameType.ToString(),
            game.Questions.Select(GameQuestionDto.From).ToArray(),
            game.CreatedAt,
            item.UsageCount,
            game.Content,
            game.TenantId,
            item.CompanyName,
            game.CountsForRanking,
            game.Difficulty.ToString(),
            item.CanChange);
    }
}
