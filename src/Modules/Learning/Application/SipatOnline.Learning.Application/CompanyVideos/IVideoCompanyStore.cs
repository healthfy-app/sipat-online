using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Which companies each video is private to. One with none is everyone's.</summary>
public interface IVideoCompanyStore
{
    /// <summary>Every private video, with its companies.</summary>
    Task<IReadOnlyList<VideoCompanies>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Gives the videos to some companies and takes them from others. A video that is gone is passed over.</summary>
    Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken);
}
