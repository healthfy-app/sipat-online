using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The likes, and what was said of the videos, counted in the companies of a scope. The likes of a video are counted per
/// video, whatever training it is in. What is shown of it, and in what words, is decided by the report.
/// </summary>
public interface IVideoLikeFigures
{
    Task<VideoLikeFigures> CountAsync(CompanyScope scope, VideoLikePeriod period, CancellationToken cancellationToken);

    /// <summary>Everything said about one video that everyone still reads.</summary>
    Task<VideoSayings> SaidAsync(string video, CompanyScope scope, CancellationToken cancellationToken);
}
