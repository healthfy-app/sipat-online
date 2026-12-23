using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>
/// What is kept of a participant's try of a game. The page sends the points: a skipped game has none, a game of questions no
/// more than its right answers allow, and no game more than the limit.
/// </summary>
public sealed record GameAttempt(string Outcome, int Score, int Stars, IReadOnlyList<GameAnswer> Answers)
{
    /// <summary>More than any game gives: what the page sends above it is cut.</summary>
    public const int MaximumScore = 20_000;

    public const int MaximumStars = 3;

    public static GameAttempt Skipped { get; } = new(ActivityOutcomes.Skipped, 0, 0, []);

    public static GameAttempt Completed(GameModule game, int score, int stars, IReadOnlyList<GameAnswer>? answers)
    {
        var kept = Asked(game, answers);
        var ceiling = Math.Min(MaximumScore, GameScoreCeiling.Of(game, kept) ?? MaximumScore);
        return new(ActivityOutcomes.Completed, Math.Clamp(score, 0, ceiling), Math.Clamp(stars, 0, MaximumStars), kept);
    }

    /// <summary>Only what the game really asks: a question it has, once, and an alternative that question has.</summary>
    private static IReadOnlyList<GameAnswer> Asked(GameModule game, IReadOnlyList<GameAnswer>? answers)
    {
        if (answers is null) return [];
        int[] options = game.GameType switch
        {
            GamificationGameType.Quiz or GamificationGameType.Scenario => game.Questions.Select(question => question.Options.Count).ToArray(),
            GamificationGameType.SafeOrRisky => (game.Content?.Cards ?? []).Select(_ => 2).ToArray(),
            _ => []
        };
        return answers.Where(answer => answer is not null && answer.Index >= 0 && answer.Index < options.Length)
            .GroupBy(answer => answer.Index)
            .Select(group => group.First())
            .Select(answer => answer with { Chosen = answer.Chosen is int chosen && chosen >= 0 && chosen < options[answer.Index] ? chosen : null })
            .ToArray();
    }
}
