using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The likes of many companies: every company for the operation, a partner's companies for the partner; one of them when
/// it is asked for. Which videos are liked, how much, where, and what was said.
/// </summary>
public sealed class GetVideoLikeReport(ICompanyAudience audience, IVideoLikeReport report) : IUseCase<VideoLikeReportQuery, VideoLikeReport>
{
    public async Task<Result<VideoLikeReport>> HandleAsync(VideoLikeReportQuery query, CancellationToken cancellationToken) =>
        await audience.ScopeAsync(cancellationToken) is { } scope
            ? Result<VideoLikeReport>.Success(await report.ReportAsync(scope.Narrow(query.CompanyId), query.Days, cancellationToken))
            : Result<VideoLikeReport>.Failure(CommentErrors.NoCompanies);
}
