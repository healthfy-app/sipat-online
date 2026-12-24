using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The report of the likes of the companies of a scope: the same one for the operation, a partner and a company, each with its own.</summary>
public sealed class VideoLikeReporting(IVideoLikeFigures figures, IVideoCards videos, IVideoLikeMemory memory, CommentOptions options, TimeProvider clock)
{
    public Task<VideoLikeReport> ReportAsync(CompanyScope scope, int? days, CancellationToken cancellationToken)
    {
        var period = VideoLikePeriod.Of(days, options.LikeReportLongestPeriod, options.LikeReportChartDays, Brasilia.Today(clock));
        return memory.KeptAsync(scope, period, token => CountAsync(scope, period, token), cancellationToken);
    }

    private async Task<VideoLikeReport> CountAsync(CompanyScope scope, VideoLikePeriod period, CancellationToken cancellationToken)
    {
        var counted = await figures.CountAsync(scope, period, cancellationToken);
        var view = new VideoLikeReportView(counted, await videos.WatchersAsync(scope.Companies, cancellationToken), options);
        return view.Of(period, await videos.OfAsync(view.Videos, scope.Companies, cancellationToken));
    }
}
