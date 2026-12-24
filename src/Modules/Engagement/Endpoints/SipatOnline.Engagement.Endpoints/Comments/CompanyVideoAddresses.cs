using SipatOnline.Engagement.Application.Comments.Likes;

namespace SipatOnline.Engagement.Endpoints.Comments;

/// <summary>
/// The pictures of a report by the company's own addresses. A video comes with the address the operation opens it by,
/// which is closed to a company: the same picture answers at the company's editor.
/// </summary>
internal static class CompanyVideoAddresses
{
    private const string OperationVideos = "/api/platform/catalog/videos/";
    private const string CompanyVideos = "/api/admin/training-editor/videos/";

    public static VideoLikeReport WithCompanyAddresses(this VideoLikeReport report) => report with
    {
        Rows = report.Rows.Select(row => row with { Picture = Of(row.Picture), Frame = Of(row.Frame) }).ToArray(),
        Attention = report.Attention.Select(item => item with { Picture = Of(item.Picture), Frame = Of(item.Frame) }).ToArray(),
        TopComments = report.TopComments.Select(item => item with { Picture = Of(item.Picture), Frame = Of(item.Frame) }).ToArray()
    };

    private static string? Of(string? address) => address?.Replace(OperationVideos, CompanyVideos, StringComparison.Ordinal);
}
