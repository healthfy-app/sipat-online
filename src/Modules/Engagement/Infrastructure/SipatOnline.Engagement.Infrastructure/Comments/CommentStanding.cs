using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A comment with where it stands for who moderates: what each list of the desk shows, and what each of its numbers counts.</summary>
public sealed class CommentStanding
{
    public VideoCommentEntity Comment { get; init; } = null!;

    /// <summary>A comment, not an answer, that everyone reads.</summary>
    public bool InSight { get; init; }

    /// <summary>A question everyone reads, and that nobody of the company, nor the operation, answered yet.</summary>
    public bool Waiting { get; init; }

    /// <summary>Somebody reported it and nobody decided.</summary>
    public bool Reported { get; init; }

    public bool Removed { get; init; }
}
