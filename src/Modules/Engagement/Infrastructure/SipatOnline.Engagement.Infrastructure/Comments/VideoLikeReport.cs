using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// The operation's view of the likes. <paramref name="PreviousLikes"/> is the period before, of the same length (null
/// for all the time); <paramref name="Rate"/> is how much of who watched liked, over every watched video.
/// </summary>
public sealed record VideoLikeReport(int Likes, int? PreviousLikes, int Videos, int People, int Comments, int Replies, int CommentLikes, int Feedbacks, int Rate,
    IReadOnlyList<VideoLikeDay> Days, IReadOnlyList<VideoLikeCompany> Companies, IReadOnlyList<VideoLikeRow> Rows,
    IReadOnlyList<VideoLikeAttention> Attention, IReadOnlyList<VideoLikeWords> LatestFeedback, IReadOnlyList<VideoLikeTopComment> TopComments);
