namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What was done in the comments, as the history keeps it. One already used does not change.</summary>
public static class CommentAuditActions
{
    /// <summary>A text the guard refused, or with a blocked word: the attempt is kept, never what was typed.</summary>
    public const string Refused = "comment.refused";
    public const string Blocked = "comment.blocked";

    public const string Removed = "comment.removed";
    public const string RemovedByAuthor = "comment.removed_by_author";
    public const string Reported = "comment.reported";

    /// <summary>The moderation looked at the reports and left it.</summary>
    public const string Kept = "comment.kept";

    /// <summary>It is no longer evidence, and goes back to the normal time.</summary>
    public const string Released = "comment.released";

    /// <summary>The comments of the whole company.</summary>
    public const string Enabled = "comments.enabled";
    public const string Disabled = "comments.disabled";
}
