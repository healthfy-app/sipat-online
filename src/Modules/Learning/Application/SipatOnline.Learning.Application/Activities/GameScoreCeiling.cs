using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>
/// The most points a game of questions can give for the answers kept: the page counts them, so the server bounds them by
/// what the right answers allow (the same sums as the page: 100 a hit, times the streak up to 3, times the level, and in
/// the quiz up to 50 for a quick answer). A request that claims more than it answered right keeps only that. Games with
/// no answers to check (memory, ordering, puzzle, risk spotting) answer null: only the platform's limit holds for them.
/// </summary>
public static class GameScoreCeiling
{
    private const int HitPoints = 100;
    private const int LongestStreak = 3;
    private const int QuickestBonus = 50;

    public static int? Of(GameModule module, IReadOnlyList<GameAnswer> kept)
    {
        var hits = module.GameType switch
        {
            GamificationGameType.Quiz or GamificationGameType.Scenario =>
                kept.Count(answer => answer.Chosen is int chosen && chosen == module.Questions[answer.Index].CorrectIndex),
            GamificationGameType.SafeOrRisky =>
                kept.Count(answer => answer.Chosen is int chosen && (chosen == 1) == module.Content!.Cards![answer.Index].Safe),
            _ => (int?)null
        };
        if (hits is not int right) return null;

        var level = module.Difficulty switch { GameDifficulty.Easy => 0.75m, GameDifficulty.Hard => 1.5m, _ => 1m };
        var points = Enumerable.Range(1, right)
            .Sum(streak => (int)Math.Round(HitPoints * Math.Min(streak, LongestStreak) * level, MidpointRounding.AwayFromZero));
        return module.GameType == GamificationGameType.Quiz ? points + right * QuickestBonus : points;
    }
}
