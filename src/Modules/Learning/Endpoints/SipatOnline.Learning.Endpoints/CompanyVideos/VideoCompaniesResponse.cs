using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

public sealed record VideoCompaniesResponse(Guid VideoId, IReadOnlyList<Guid> CompanyIds)
{
    public static VideoCompaniesResponse From(VideoCompanies video) => new(video.VideoId, video.CompanyIds);
}
