namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>What the database counts of the likes in the companies of a scope, for one period.</summary>
/// <param name="Likes">Every video liked in every company, all the time.</param>
/// <param name="People">How many people liked something in the period.</param>
/// <param name="LikesBefore">The likes of the period before, of the same length; zero for all the time.</param>
/// <param name="Days">The likes of each day of the chart, as the day is in Brasília; a day without likes is not there.</param>
/// <param name="CommentLikes">The likes the comments and answers under the videos got in the period.</param>
/// <param name="TopComments">The comments and answers that got the most likes in the period, the first ones first.</param>
/// <param name="LatestFeedback">The last words that came with a like in the period, the newest first.</param>
public sealed record VideoLikeFigures(IReadOnlyList<VideoLikeCount> Likes, int People, int LikesBefore, IReadOnlyDictionary<DateOnly, int> Days,
    IReadOnlyList<VideoTalkCount> Talk, int CommentLikes, IReadOnlyList<SaidComment> TopComments, IReadOnlyList<LikeFeedback> LatestFeedback, SpokenNames Names);
