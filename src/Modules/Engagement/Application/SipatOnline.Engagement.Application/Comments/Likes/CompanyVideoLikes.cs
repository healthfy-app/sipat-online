namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The report of the likes as the company itself reads it: nothing of other companies, the pictures by the company's
/// own addresses, and the feedback of a like without who wrote it. The comments under the videos keep their authors,
/// who signed them in front of everyone.
/// </summary>
internal static class CompanyVideoLikes
{
    private const string Someone = "Um colaborador";
    private const string OperationVideos = "/api/platform/catalog/videos/";
    private const string CompanyVideos = "/api/admin/training-editor/videos/";

    public static VideoLikeReport Of(VideoLikeReport report) => report with
    {
        Companies = [],
        Rows = report.Rows.Select(row => row with { Companies = [], Picture = Address(row.Picture), Frame = Address(row.Frame) }).ToArray(),
        Attention = report.Attention.Select(item => item with { Picture = Address(item.Picture), Frame = Address(item.Frame) }).ToArray(),
        LatestFeedback = report.LatestFeedback.Select(Unsigned).ToArray(),
        TopComments = report.TopComments.Select(item => item with { Picture = Address(item.Picture), Frame = Address(item.Frame) }).ToArray()
    };

    public static VideoLikeConversation Of(VideoLikeConversation conversation) =>
        conversation with { Feedback = conversation.Feedback.Select(Unsigned).ToArray() };

    private static VideoLikeWords Unsigned(VideoLikeWords words) => words with { Author = Someone };

    private static string? Address(string? address) => address?.Replace(OperationVideos, CompanyVideos, StringComparison.Ordinal);
}
