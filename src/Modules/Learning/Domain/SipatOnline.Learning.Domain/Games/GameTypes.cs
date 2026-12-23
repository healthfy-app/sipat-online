namespace SipatOnline.Learning.Domain.Games;

/// <summary>The kinds of game, by their names.</summary>
public static class GameTypes
{
    /// <summary>The kind of this name, whatever the case; null when it is not one there is.</summary>
    public static GamificationGameType? Of(string? name) =>
        Enum.TryParse<GamificationGameType>(name, true, out var type) && Enum.IsDefined(type) ? type : null;
}
