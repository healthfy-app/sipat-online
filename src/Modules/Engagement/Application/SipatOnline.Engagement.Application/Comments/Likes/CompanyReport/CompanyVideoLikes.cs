namespace SipatOnline.Engagement.Application.Comments.Likes.CompanyReport;

/// <summary>The report of the likes as the company itself reads it: nothing that compares companies.</summary>
internal static class CompanyVideoLikes
{
    public static VideoLikeReport Of(VideoLikeReport report) =>
        report with { Companies = [], Rows = report.Rows.Select(row => row with { Companies = [] }).ToArray() };
}
