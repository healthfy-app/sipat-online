namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The operation's view of the likes. <paramref name="PreviousLikes"/> is the period before, of the same length (null
/// for all the time); <paramref name="Rate"/> is how much of who watched liked, over every watched video.
/// </summary>
public sealed record VideoLikeReport(int Likes, int? PreviousLikes, int Videos, int People, int Comments, int Replies, int CommentLikes, int Feedbacks, int Rate,
    IReadOnlyList<VideoLikeDay> Days, IReadOnlyList<VideoLikeCompany> Companies, IReadOnlyList<VideoLikeRow> Rows,
    IReadOnlyList<VideoLikeAttention> Attention, IReadOnlyList<VideoLikeWords> LatestFeedback, IReadOnlyList<VideoLikeTopComment> TopComments);
