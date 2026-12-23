using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Endpoints.Activities;

/// <summary>A game with all the page needs to play it. How many trainings use it is not told to the participant: always 0.</summary>
public sealed record ActivityGameResponse(Guid Id, string Title, string GameType, IReadOnlyList<GameQuestion> Questions, GameContent? Content,
    DateTimeOffset CreatedAt, bool CountsForRanking, string Difficulty, int UsageCount)
{
    public static ActivityGameResponse From(GameModule game) => new(game.Id, game.Title, game.GameType.ToString(), game.Questions,
        game.Content, game.CreatedAt, game.CountsForRanking, game.Difficulty.ToString(), 0);
}
