using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Domain.Activities;

/// <summary>
/// What is kept of a participant's try of a game. The page sends the points: a skipped game has none, a game of questions no
/// more than its right answers allow, another no more than its board does, and no game more than the limit.
/// </summary>
public sealed record GameAttempt(string Outcome, int Score, int Stars, IReadOnlyList<KeptAnswer> Answers)
{
    /// <summary>More than any game gives: what the page sends above it is cut.</summary>
    public const int MaximumScore = 20_000;

    public const int MaximumStars = 3;

    public static GameAttempt Skipped { get; } = new(ActivityOutcomes.Skipped, 0, 0, []);

    public static GameAttempt Completed(GameModule game, int score, int stars, IReadOnlyList<GameAnswer>? answers)
    {
        var asked = game.Asks();
        var given = Asked(asked, answers);
        var ceiling = Math.Min(MaximumScore, GameScoreCeiling.Of(game, given));
        return new(ActivityOutcomes.Completed, Math.Clamp(score, 0, ceiling), Math.Clamp(stars, 0, MaximumStars),
            [.. given.Select(answer => new KeptAnswer(asked[answer.Index].Number, answer.Correct, answer.Chosen))]);
    }

    /// <summary>Only what the game really asks: a question it has, once, and an alternative that question has.</summary>
    private static IReadOnlyList<GameAnswer> Asked(IReadOnlyList<AskedQuestion> asked, IReadOnlyList<GameAnswer>? answers)
    {
        if (answers is null) return [];
        return answers.Where(answer => answer is not null && answer.Index >= 0 && answer.Index < asked.Count)
            .GroupBy(answer => answer.Index)
            .Select(group => group.First())
            .Select(answer => answer with { Chosen = answer.Chosen is int chosen && chosen >= 0 && chosen < asked[answer.Index].Options.Count ? chosen : null })
            .ToArray();
    }
}
