using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>What a game needs to be kept: a known kind, a name, valid questions for a quiz and valid content for the others.</summary>
public static class GameRules
{
    public static Result<CleanGame> Clean(GameDefinition game)
    {
        if (game.GameType is not { } type || !Enum.IsDefined(type)) return GameErrors.TypeInvalid;
        var title = game.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > GameLimits.MaximumTitleLength) return GameErrors.TitleInvalid;

        var cleaned = new List<GameQuestion>();
        foreach (var question in game.Questions ?? [])
        {
            var text = question.Text?.Trim();
            var options = (question.Options ?? []).Select(option => option?.Trim() ?? string.Empty).ToArray();
            if (string.IsNullOrWhiteSpace(text) || text.Length > GameLimits.MaximumQuestionLength ||
                options.Length is < GameLimits.MinimumOptions or > GameLimits.MaximumOptions ||
                options.Any(option => option.Length is 0 or > GameLimits.MaximumTextLength) ||
                question.CorrectIndex < 0 || question.CorrectIndex >= options.Length)
                return GameErrors.QuestionInvalid;

            cleaned.Add(new GameQuestion(text, options, question.CorrectIndex));
        }

        var asks = type is GamificationGameType.Quiz or GamificationGameType.Scenario;
        if (cleaned.Count > GameLimits.MaximumQuestions || (asks && cleaned.Count == 0)) return GameErrors.QuestionsInvalid;
        if (!asks && !IsContentValid(type, game.Content)) return GameErrors.ContentInvalid;
        return Result<CleanGame>.Success(new CleanGame(title, type, cleaned));
    }

    /// <summary>The name of a copy: it says so, up to where a name fits.</summary>
    public static string CopyTitle(string title)
    {
        var copy = title + CopyWords.Suffix;
        return copy.Length > GameLimits.MaximumTitleLength ? copy[..GameLimits.MaximumTitleLength] : copy;
    }

    private static bool IsContentValid(GamificationGameType type, GameContent? content)
    {
        if (content is null) return false;
        static bool Text(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= GameLimits.MaximumTextLength;
        var image = content.ImageUrl;
        var validImage = image is { Length: > 0 and <= GameLimits.MaximumImageAddressLength } &&
            ((image.StartsWith('/') && !image.StartsWith("//") && !image.Contains('\\')) ||
             (Uri.TryCreate(image, UriKind.Absolute, out var uri) && uri.Scheme == "https"));
        return type switch
        {
            GamificationGameType.Puzzle => validImage && content.Columns is >= GameLimits.MinimumColumns and <= GameLimits.MaximumColumns,
            GamificationGameType.Memory => content.Pairs is { Count: >= GameLimits.MinimumPieces and <= GameLimits.MaximumPieces } pairs &&
                pairs.All(pair => pair is not null && Text(pair.First) && Text(pair.Second)),
            GamificationGameType.Ordering => content.Items is { Count: >= GameLimits.MinimumPieces and <= GameLimits.MaximumPieces } items &&
                items.All(Text) && items.Distinct(StringComparer.Ordinal).Count() == items.Count,
            GamificationGameType.RiskSpotting => validImage && content.Risks is { Count: >= 1 and <= GameLimits.MaximumRisks } risks &&
                risks.All(risk => risk is not null && Text(risk.Label) &&
                    risk.X >= 0 && risk.Y >= 0 && risk.Width > 0 && risk.Height > 0 &&
                    risk.X + risk.Width <= 100 && risk.Y + risk.Height <= 100),
            GamificationGameType.SafeOrRisky => content.Cards is { Count: >= GameLimits.MinimumCards and <= GameLimits.MaximumCards } cards &&
                cards.All(card => card is not null && Text(card.Text) && (card.Explanation is null || card.Explanation.Length <= GameLimits.MaximumReasonLength)),
            _ => false
        };
    }
}
