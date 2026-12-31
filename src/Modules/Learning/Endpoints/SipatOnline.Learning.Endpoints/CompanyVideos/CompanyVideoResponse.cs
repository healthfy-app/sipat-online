using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>A video of the company, and the trainings that have it, of the ones whoever asks sees.</summary>
public sealed record CompanyVideoResponse(PlatformCourseVideoResponse Video, IReadOnlyList<CompanyVideoTraining> Trainings)
{
    public static CompanyVideoResponse From(CompanyVideo item) => new(PlatformCourseVideoResponse.From(item.Video), item.Trainings);
}
