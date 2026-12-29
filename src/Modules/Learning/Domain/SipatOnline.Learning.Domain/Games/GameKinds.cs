namespace SipatOnline.Learning.Domain.Games;

/// <summary>What the kinds of game are made of.</summary>
public static class GameKinds
{
    /// <summary>Whether a game of this kind is a list of questions to answer; the others are made of their content.</summary>
    public static bool HasQuestions(this GamificationGameType kind) => kind is GamificationGameType.Quiz or GamificationGameType.Scenario;

    /// <summary>Whether it is a deck of situations, each to be told safe or risky.</summary>
    public static bool HasSituations(this GamificationGameType kind) => kind is GamificationGameType.SafeOrRisky or GamificationGameType.RiskCut;
}
