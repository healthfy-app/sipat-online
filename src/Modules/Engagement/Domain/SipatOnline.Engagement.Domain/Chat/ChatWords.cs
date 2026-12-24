using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>What a message may say, and the short texts (reasons) that go with what is done in the chat.</summary>
public static class ChatWords
{
    /// <summary>Why a message is kept as evidence while a serious report waits.</summary>
    public const string SeriousReport = "Denúncia grave em análise";

    /// <summary>The message cleaned, when its size is right. What it carries is checked apart: see <see cref="Refusal"/>.</summary>
    public static Result<string> Of(string? text)
    {
        if (text is { Length: > ChatLimits.MaximumLength * 2 }) return Result<string>.Failure(ChatErrors.TooLong);
        var body = TextGuard.Clean(text);
        if (body.Length == 0) return Result<string>.Failure(ChatErrors.Empty);
        return body.Length > ChatLimits.MaximumLength ? Result<string>.Failure(ChatErrors.TooLong) : Result<string>.Success(body);
    }

    public static DomainError? Refusal(string body) => TextGuard.Refusal(body) is { } why ? ChatErrors.Unsafe(why) : null;

    /// <summary>A reason cleaned and cut to its size; nothing when nothing was said.</summary>
    public static string? Short(string? text, int length)
    {
        var value = TextGuard.Clean(text);
        return string.IsNullOrEmpty(value) ? null : value.Length > length ? value[..length] : value;
    }

    /// <summary>The words the operation asked to block, cleaned and one per key; none when none is right.</summary>
    public static IReadOnlyList<(string Word, string Key)> Blocked(IEnumerable<string?>? words) =>
        (words ?? []).Select(word => (Word: (word ?? string.Empty).Trim(), Key: WordFilter.Key(word)))
            .Where(item => item.Word.Length is > 0 and <= ChatLimits.WordLength && item.Key.Length >= ChatLimits.WordKeyLength)
            .GroupBy(item => item.Key).Select(group => group.First()).ToList();
}
