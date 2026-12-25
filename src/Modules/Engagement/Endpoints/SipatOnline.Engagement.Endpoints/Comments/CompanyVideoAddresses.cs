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

    /// <summary>
    /// The same for a partner, whose report joins its companies: each cover says a company it is read in, and the server
    /// checks that the company is the partner's before it answers.
    /// </summary>
    public static VideoLikeReport WithPartnerAddresses(this VideoLikeReport report)
    {
        var any = report.Companies.Select(company => (Guid?)company.Id).FirstOrDefault();
        var ofVideo = report.Rows.ToDictionary(row => row.Reference, row => row.Companies.Select(company => (Guid?)company.Id).FirstOrDefault(), StringComparer.Ordinal);
        return report with
        {
            Rows = report.Rows.Select(row => row with { Picture = Of(row.Picture, ofVideo[row.Reference]), Frame = Of(row.Frame, ofVideo[row.Reference]) }).ToArray(),
            Attention = report.Attention.Select(item => (Item: item, Company: ofVideo.GetValueOrDefault(item.Reference) ?? any))
                .Select(found => found.Item with { Picture = Of(found.Item.Picture, found.Company), Frame = Of(found.Item.Frame, found.Company) }).ToArray(),
            TopComments = report.TopComments.Select(item => (Item: item, Company: report.Companies.FirstOrDefault(company => company.Name == item.Company)?.Id ?? any))
                .Select(found => found.Item with { Picture = Of(found.Item.Picture, found.Company), Frame = Of(found.Item.Frame, found.Company) }).ToArray()
        };
    }

    private static string? Of(string? address, Guid? company)
    {
        if (address?.StartsWith(OperationVideos, StringComparison.Ordinal) is not true) return address;
        return company is { } known ? $"{Of(address)}{(address.Contains('?', StringComparison.Ordinal) ? '&' : '?')}company={known:D}" : null;
    }

    private static string? Of(string? address) => address?.Replace(OperationVideos, CompanyVideos, StringComparison.Ordinal);
}
