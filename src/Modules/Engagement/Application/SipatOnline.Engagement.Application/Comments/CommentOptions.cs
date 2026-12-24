namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The times the comments keep to, and how much the report of the likes shows. Section <c>Comments</c> of the settings; the defaults are the ones the product was made with.</summary>
public sealed class CommentOptions
{
    public const string SectionName = "Comments";

    /// <summary>The same words again within this time are the same comment: a second tap, or a retry on a bad connection.</summary>
    public TimeSpan SameComment { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Everyone opens the same video in the same week: how many comments it has is kept this long.</summary>
    public TimeSpan TotalKept { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>The page of the likes counts every company again after this long.</summary>
    public TimeSpan LikeReportKept { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>The page of the likes lists this many videos, the most liked first.</summary>
    public int LikeReportVideos { get; set; } = 200;

    /// <summary>Beside each video, this many companies, the ones that liked it most.</summary>
    public int LikeReportCompanies { get; set; } = 5;

    /// <summary>The last words that came with a like.</summary>
    public int LikeReportFeedbacks { get; set; } = 8;

    /// <summary>The comments and answers that got the most likes.</summary>
    public int LikeReportComments { get; set; } = 10;

    /// <summary>The chart of "all the time" shows this many days, the last ones.</summary>
    public int LikeReportChartDays { get; set; } = 90;

    /// <summary>The longest period one asks for, in days; more than it is all the time.</summary>
    public int LikeReportLongestPeriod { get; set; } = 366;

    /// <summary>A video with more comments, or more words of likes, than this shows the newest ones.</summary>
    public int LikeConversation { get; set; } = 500;

    public bool IsValid => SameComment > TimeSpan.Zero && TotalKept > TimeSpan.Zero && LikeReportKept > TimeSpan.Zero &&
        new[] { LikeReportVideos, LikeReportCompanies, LikeReportFeedbacks, LikeReportComments, LikeReportChartDays, LikeReportLongestPeriod, LikeConversation }.All(limit => limit > 0);
}
