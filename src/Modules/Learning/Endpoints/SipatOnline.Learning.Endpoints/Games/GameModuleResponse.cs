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

    public static GameModuleResponse From(LibraryGameModule item) => new(
        item.Module.Id,
        item.Module.Title,
        item.Module.GameType.ToString(),
        item.Module.Questions.Select(GameQuestionDto.From).ToArray(),
        item.Module.CreatedAt,
        item.UsageCount,
        item.Module.Content,
        item.Module.TenantId,
        item.CompanyName,
        item.Module.CountsForRanking,
        item.Module.Difficulty.ToString(),
        item.CanChange);
}
