using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Domain.Activities;

/// <summary>
/// The most points a game can give, by the same sums as the page: 100 a hit (200 a pair of the memory game, 60 a card put in
/// its group, 100 a step of a list put in order), times the streak up to 3, times the level; in the quiz up to 50 for a quick
/// answer, and 10 for each light still on when a secret word is found. The page counts the points, so the server bounds them: a
/// game of questions by its right answers, and one that asks nothing by its board (each pair, each risk, each piece hit once).
/// A request that claims more keeps only that.
/// </summary>
public static class GameScoreCeiling
{
    private const int HitPoints = 100;
    private const int PairPoints = 200;
    private const int SortedCardPoints = 60;
    private const int LongestStreak = 3;
    private const int QuickestBonus = 50;
    private const int LightPoints = 10;

    public static int Of(GameModule module, IReadOnlyList<GameAnswer> kept) => module.GameType switch
    {
        GamificationGameType.Quiz => Hits(module, Right(module, kept)) + Right(module, kept) * QuickestBonus,
        GamificationGameType.Scenario or GamificationGameType.SafeOrRisky or GamificationGameType.RiskCut => Hits(module, Right(module, kept)),
        GamificationGameType.Memory => Hits(module, CountOf(module.Content?.Pairs), PairPoints),
        GamificationGameType.RiskSpotting => Hits(module, CountOf(module.Content?.Risks)),
        GamificationGameType.Puzzle => Hits(module, Pieces(module)),
        GamificationGameType.Sorting => Hits(module, Math.Min(module.Content?.Groups?.Sum(group => group.Items.Count) ?? 0, GameLimits.DealtCards), SortedCardPoints),
        GamificationGameType.FillGap => Hits(module, CountOf(module.Content?.Items)),
        GamificationGameType.WordSearch => Hits(module, Words(module, GameLimits.HiddenWords)),
        GamificationGameType.SecretWord => Hits(module, Words(module, GameLimits.GuessedWords)) + Words(module, GameLimits.GuessedWords) * Lights(module) * LightPoints,
        // the whole list in its order is a single hit
        GamificationGameType.Ordering => Hits(module, 1, CountOf(module.Content?.Items) * HitPoints),
        _ => throw new InvalidOperationException($"The points of the game {module.GameType} are not bounded.")
    };

    /// <summary>So many hits, none missed in between.</summary>
    private static int Hits(GameModule module, int hits, int points = HitPoints)
    {
        var level = module.Difficulty switch { GameDifficulty.Easy => 0.75m, GameDifficulty.Hard => 1.5m, _ => 1m };
        return Enumerable.Range(1, hits)
            .Sum(streak => (int)Math.Round(points * Math.Min(streak, LongestStreak) * level, MidpointRounding.AwayFromZero));
    }

    private static int Right(GameModule module, IReadOnlyList<GameAnswer> kept)
    {
        var asked = module.Asks();
        return kept.Count(answer => answer.Chosen == asked[answer.Index].CorrectIndex);
    }

    /// <summary>The words of one try.</summary>
    private static int Words(GameModule module, int most) => Math.Min(CountOf(module.Content?.Pairs), most);

    private static int CountOf<T>(IReadOnlyList<T>? items) => items?.Count ?? 0;

    /// <summary>The wrong letters a secret word stands, a light for each.</summary>
    private static int Lights(GameModule module) => module.Difficulty is GameDifficulty.Hard ? 4 : 6;

    /// <summary>The level takes a row and a column of the picture, or adds them.</summary>
    private static int Pieces(GameModule module)
    {
        var columns = (module.Content?.Columns ?? 2) + module.Difficulty switch { GameDifficulty.Easy => -1, GameDifficulty.Hard => 1, _ => 0 };
        return Math.Max(2, columns) * Math.Max(2, columns);
    }
}
