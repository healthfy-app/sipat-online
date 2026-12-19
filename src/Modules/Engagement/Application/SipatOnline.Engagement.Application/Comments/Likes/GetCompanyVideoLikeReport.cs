using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The administrator reads the likes of their own company. The company is the one of the session, never one that is asked for.</summary>
public sealed class GetCompanyVideoLikeReport(CommentAccess access, IVideoLikeReport report) : IUseCase<CompanyVideoLikeReportQuery, VideoLikeReport>
{
    public async Task<Result<VideoLikeReport>> HandleAsync(CompanyVideoLikeReportQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<VideoLikeReport>.Failure(found.Error);
        // the numbers are of the whole company: a coordinator, who reaches only their units, does not read them
        if (!found.Value.Reach.WholeCompany) return Result<VideoLikeReport>.Failure(CommentErrors.AdministratorReadsLikes);
        return Result<VideoLikeReport>.Success(CompanyVideoLikes.Of(await report.ReportAsync(CompanyScope.Of(found.Value.Tenant), query.Days, cancellationToken)));
    }
}
