namespace SipatOnline.Learning.Domain.Games;

/// <summary>What each kind of game that asks no questions needs in its content: a rule for each kind.</summary>
internal static class GameContentRules
{
    /// <summary>Whether the content is enough to play a game of this kind. No other kind is played with content alone.</summary>
    public static bool AreMet(GamificationGameType type, GameContent? content) => content is not null && type switch
    {
        GamificationGameType.Puzzle => IsPuzzle(content),
        GamificationGameType.Memory => IsMemory(content),
        GamificationGameType.Ordering => IsOrdering(content),
        GamificationGameType.RiskSpotting => IsRiskSpotting(content),
        GamificationGameType.SafeOrRisky => IsSafeOrRisky(content),
        _ => false
    };

    /// <summary>A picture, and in how many columns it is cut.</summary>
    private static bool IsPuzzle(GameContent content) =>
        IsPictureAddress(content.ImageUrl) && content.Columns is >= GameLimits.MinimumColumns and <= GameLimits.MaximumColumns;

    private static bool IsMemory(GameContent content) =>
        content.Pairs is { Count: >= GameLimits.MinimumPieces and <= GameLimits.MaximumPieces } pairs &&
        pairs.All(pair => pair is not null && IsText(pair.First) && IsText(pair.Second));

    /// <summary>Items that are all different: the same one twice would have two right places.</summary>
    private static bool IsOrdering(GameContent content) =>
        content.Items is { Count: >= GameLimits.MinimumPieces and <= GameLimits.MaximumPieces } items &&
        items.All(IsText) && items.Distinct(StringComparer.Ordinal).Count() == items.Count;

    private static bool IsRiskSpotting(GameContent content) =>
        IsPictureAddress(content.ImageUrl) &&
        content.Risks is { Count: >= 1 and <= GameLimits.MaximumRisks } risks &&
        risks.All(risk => risk is not null && IsText(risk.Label) && IsInsideThePicture(risk));

    private static bool IsSafeOrRisky(GameContent content) =>
        content.Cards is { Count: >= GameLimits.MinimumCards and <= GameLimits.MaximumCards } cards &&
        cards.All(card => card is not null && IsText(card.Text) &&
            (card.Explanation is null || card.Explanation.Length <= GameLimits.MaximumReasonLength));

    private static bool IsText(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= GameLimits.MaximumTextLength;

    /// <summary>An address of ours, which starts with one slash, or one of the internet, with https.</summary>
    private static bool IsPictureAddress(string? address) =>
        address is { Length: > 0 and <= GameLimits.MaximumImageAddressLength } &&
        ((address.StartsWith('/') && !address.StartsWith("//") && !address.Contains('\\')) ||
         (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme == "https"));

    /// <summary>The risk is a rectangle in hundredths of the picture.</summary>
    private static bool IsInsideThePicture(GameRisk risk) =>
        risk.X >= 0 && risk.Y >= 0 && risk.Width > 0 && risk.Height > 0 && risk.X + risk.Width <= 100 && risk.Y + risk.Height <= 100;
}
