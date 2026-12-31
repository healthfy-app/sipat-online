using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

namespace SipatOnline.Engagement.Application.Comments.Likes.CompanyReport;

/// <summary>The administrator reads the likes of their own company. The company is the one of the session, never one that is asked for.</summary>
public sealed class GetCompanyVideoLikeReport(LikeReach reach, VideoLikeReporting report) : IUseCase<CompanyVideoLikeReportQuery, VideoLikeReport>
{
    public async Task<Result<VideoLikeReport>> HandleAsync(CompanyVideoLikeReportQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(LikesOf.ThisCompany, cancellationToken);
        return scope.IsSuccess
            ? Result<VideoLikeReport>.Success(CompanyVideoLikes.Of(await report.ReportAsync(scope.Value, query.Days, cancellationToken)))
            : scope.Error;
    }
}
