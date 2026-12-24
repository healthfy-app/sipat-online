using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>How the author of a comment shows.</summary>
public sealed record CommentAuthor(string Name, string? Picture, Guid? UnitId)
{
    /// <summary>The company answering, to who does not reach the one who answered.</summary>
    public static CommentAuthor Company { get; } = new(SpeakerNames.Company, null, null);

    /// <summary>As everyone reads it: the operation is itself, whoever of it wrote.</summary>
    /// <param name="account">The person as they are now; null when their account is gone.</param>
    public static CommentAuthor Of(CommentAuthor? account, bool fromOperation) =>
        account is null || fromOperation ? new CommentAuthor(SpeakerNames.Of(null, fromOperation), null, null) : account;
}
