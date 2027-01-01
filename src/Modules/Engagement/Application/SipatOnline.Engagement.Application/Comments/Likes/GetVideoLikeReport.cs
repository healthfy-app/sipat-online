using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The likes of many companies: every company for the operation, a partner's companies for the partner; one of them when
/// it is asked for. Which videos are liked, how much, where, and what was said.
/// </summary>
public sealed class GetVideoLikeReport(LikeReach reach, VideoLikeReporting report) : IUseCase<VideoLikeReportQuery, VideoLikeReport>
{
    public async Task<Result<VideoLikeReport>> HandleAsync(VideoLikeReportQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(LikesOf.Companies(query.CompanyId), cancellationToken);
        return scope.IsSuccess ? Result<VideoLikeReport>.Success(await report.ReportAsync(scope.Value, query.Days, cancellationToken)) : scope.Error;
    }
}
