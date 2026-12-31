using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The period a page of the likes asks for: the same days for its numbers and for the lists behind them.</summary>
public sealed class LikePeriods(CommentOptions options, TimeProvider clock)
{
    public VideoLikePeriod Of(int? days) => VideoLikePeriod.Of(days, options.LikeReportLongestPeriod, options.LikeReportChartDays, Brasilia.Today(clock));
}
