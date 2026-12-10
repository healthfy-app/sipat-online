namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>How much the comments hold: the size of a comment, and how many come at a time.</summary>
public static class CommentLimits
{
    /// <summary>A comment, an answer or the feedback of a like.</summary>
    public const int MaximumLength = 1000;

    /// <summary>The comments under a video, a page at a time, each with its first answers.</summary>
    public const int PageSize = 10;

    public const int FirstReplies = 2;

    /// <summary>The answers of a comment, asked for after the first ones.</summary>
    public const int ReplyPageSize = 50;

    /// <summary>The moderation's list, a page at a time, with up to this many answers of its conversations.</summary>
    public const int ModerationPageSize = 20;

    public const int ModerationReplies = 500;

    /// <summary>Enough for every video a person may have liked; the list of videos only marks them.</summary>
    public const int LikesOfPerson = 1000;
}
