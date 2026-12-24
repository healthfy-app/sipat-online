using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>A comment as it is kept, or why it cannot be: first its size, then what the text guard refuses.</summary>
public static class CommentWords
{
    /// <param name="empty">What is said when nothing is left: publishing a comment, or sending the feedback of a like.</param>
    public static Result<string> Of(string? text, DomainError empty)
    {
        if (text is { Length: > CommentLimits.MaximumLength * 2 }) return Result<string>.Failure(CommentErrors.TooLong);
        var body = TextGuard.Clean(text);
        if (body.Length == 0) return Result<string>.Failure(empty);
        return body.Length > CommentLimits.MaximumLength ? Result<string>.Failure(CommentErrors.TooLong) : Result<string>.Success(body);
    }

    /// <summary>Why the guard refuses the text (made to freeze a phone, a link), or null.</summary>
    /// <param name="said">How it is said: of a comment, or of the feedback of a like.</param>
    public static DomainError? Refusal(string body, Func<TextRefusal, DomainError> said) => TextGuard.Refusal(body) is { } why ? said(why) : null;
}
