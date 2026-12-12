namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The report of the likes as the company itself reads it: nothing of other companies, and the pictures by the
/// company's own addresses.
/// </summary>
internal static class CompanyVideoLikes
{
    private const string OperationVideos = "/api/platform/catalog/videos/";
    private const string CompanyVideos = "/api/admin/training-editor/videos/";

    public static VideoLikeReport Of(VideoLikeReport report) => report with
    {
        Companies = [],
        Rows = report.Rows.Select(row => row with { Companies = [], Picture = Address(row.Picture), Frame = Address(row.Frame) }).ToArray(),
        Attention = report.Attention.Select(item => item with { Picture = Address(item.Picture), Frame = Address(item.Frame) }).ToArray(),
        TopComments = report.TopComments.Select(item => item with { Picture = Address(item.Picture), Frame = Address(item.Frame) }).ToArray()
    };

    private static string? Address(string? address) => address?.Replace(OperationVideos, CompanyVideos, StringComparison.Ordinal);
}
