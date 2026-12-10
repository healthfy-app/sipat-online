using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The operation reads the likes of every company: which videos are liked, how much, where, and what was said.</summary>
public sealed class GetVideoLikeReport(IVideoLikeReport report) : IUseCase<VideoLikeReportQuery, VideoLikeReport>
{
    public async Task<Result<VideoLikeReport>> HandleAsync(VideoLikeReportQuery query, CancellationToken cancellationToken) =>
        Result<VideoLikeReport>.Success(await report.ReportAsync(query.CompanyId, query.Days, cancellationToken));
}
