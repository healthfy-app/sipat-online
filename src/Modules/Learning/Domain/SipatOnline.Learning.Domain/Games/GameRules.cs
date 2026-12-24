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

        var questions = new List<GameQuestion>();
        foreach (var question in game.Questions ?? [])
        {
            if (Clean(question) is not { } clean) return GameErrors.QuestionInvalid;
            questions.Add(clean);
        }

        var asks = type is GamificationGameType.Quiz or GamificationGameType.Scenario;
        if (questions.Count > GameLimits.MaximumQuestions || (asks && questions.Count == 0)) return GameErrors.QuestionsInvalid;
        if (!asks && !GameContentRules.AreMet(type, game.Content)) return GameErrors.ContentInvalid;
        return Result<CleanGame>.Success(new CleanGame(title, type, questions));
    }

    /// <summary>The name of a copy: it says so, up to where a name fits.</summary>
    public static string CopyTitle(string title)
    {
        var copy = title + CopyWords.Suffix;
        return copy.Length > GameLimits.MaximumTitleLength ? copy[..GameLimits.MaximumTitleLength] : copy;
    }

    /// <summary>The question with its texts trimmed; none when it has no text, no options to choose from or no right one among them.</summary>
    private static GameQuestion? Clean(GameQuestion question)
    {
        var text = question.Text?.Trim();
        var options = (question.Options ?? []).Select(option => option?.Trim() ?? string.Empty).ToArray();
        if (string.IsNullOrWhiteSpace(text) || text.Length > GameLimits.MaximumQuestionLength) return null;
        if (options.Length is < GameLimits.MinimumOptions or > GameLimits.MaximumOptions ||
            options.Any(option => option.Length is 0 or > GameLimits.MaximumTextLength)) return null;
        return question.CorrectIndex >= 0 && question.CorrectIndex < options.Length
            ? new GameQuestion(text, options, question.CorrectIndex)
            : null;
    }
}
