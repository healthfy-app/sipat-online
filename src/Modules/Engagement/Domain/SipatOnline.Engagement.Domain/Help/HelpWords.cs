using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What is written in the help, as it is kept: a message checked, the excerpt of a request, a line of context.</summary>
public static class HelpWords
{
    /// <summary>The text as it will be kept, or why it cannot be. Only who asked and who answers read it, so no word or link is refused.</summary>
    public static Result<string> Message(string? text)
    {
        if (text is { Length: > HelpLimits.MaximumLength * 2 }) return Result<string>.Failure(HelpErrors.TooLong);
        var body = TextGuard.Clean(text);
        if (body.Length == 0) return Result<string>.Failure(HelpErrors.Empty);
        return body.Length > HelpLimits.MaximumLength ? Result<string>.Failure(HelpErrors.TooLong) : Result<string>.Success(body);
    }

    public static string ExcerptOf(string body)
    {
        var line = string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= HelpLimits.ExcerptLength ? line : $"{Cut(line, HelpLimits.ExcerptLength - 1).TrimEnd()}…";
    }

    /// <summary>One line of context, cleaned and cut; null when nothing is left.</summary>
    public static string? Line(string? text)
    {
        if (text is null or { Length: > HelpLimits.ContextLength * 10 }) return null;
        var line = string.Join(' ', TextGuard.Clean(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length == 0 ? null : Cut(line, HelpLimits.ContextLength);
    }

    /// <summary>A frequent question as it is kept: on one line.</summary>
    public static string Question(string? text) => string.Join(' ', TextGuard.Clean(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Never in the middle of a character that takes two.</summary>
    private static string Cut(string text, int length) =>
        text.Length <= length ? text : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
}
