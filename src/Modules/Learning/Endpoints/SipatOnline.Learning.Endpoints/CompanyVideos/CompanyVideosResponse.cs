using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>The videos of the company, the room they take and whether it may send more.</summary>
public sealed record CompanyVideosResponse(IReadOnlyList<CompanyVideoResponse> Videos, long UsedBytes, long QuotaBytes, bool TermsAccepted, bool CanSend)
{
    public static CompanyVideosResponse From(CompanyVideoLibrary library) => new(
        library.Videos.Select(CompanyVideoResponse.From).ToArray(),
        library.UsedBytes, library.QuotaBytes, library.TermsAccepted, library.CanSend);
}
