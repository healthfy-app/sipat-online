using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

public sealed record SaveGameModuleRequest(
    string? Title,
    string? GameType,
    IReadOnlyList<GameQuestionDto>? Questions,
    GameContent? Content = null,
    bool? CountsForRanking = null,
    string? Difficulty = null)
{
    /// <summary>The level asked for; null when it was not said, or is not one there is.</summary>
    internal GameDifficulty? Level => Choice.Of<GameDifficulty>(Difficulty);

    internal GameDefinition ToDefinition() =>
        new(Title, Choice.Of<GamificationGameType>(GameType), Questions?.Select(question => question.ToQuestion()).ToArray(), Content);
}
