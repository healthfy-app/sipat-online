namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The times the comments keep to. Section <c>Comments</c> of the settings; the defaults are the ones the product was made with.</summary>
public sealed class CommentOptions
{
    public const string SectionName = "Comments";

    /// <summary>The same words again within this time are the same comment: a second tap, or a retry on a bad connection.</summary>
    public TimeSpan SameComment { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Everyone opens the same video in the same week: how many comments it has is kept this long.</summary>
    public TimeSpan TotalKept { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>The page of the likes counts every company again after this long.</summary>
    public TimeSpan LikeReportKept { get; set; } = TimeSpan.FromSeconds(30);

    public bool IsValid => SameComment > TimeSpan.Zero && TotalKept > TimeSpan.Zero && LikeReportKept > TimeSpan.Zero;
}
