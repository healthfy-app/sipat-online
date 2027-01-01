using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>
/// Who is behind each number of the likes, a page at a time and by name. What is listed is what
/// <see cref="IVideoLikeFigures"/> counts, so a number and its list say the same.
/// </summary>
public interface IVideoLikeLists
{
    Task<Page<GivenLike>> LikesAsync(CompanyScope scope, LikesAsked which, ListAsked list, CancellationToken cancellationToken);

    /// <summary>The same likes, by who gave them.</summary>
    Task<Page<Liker>> PeopleAsync(CompanyScope scope, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken);

    /// <summary>The comments and answers written in the period or, <paramref name="onlyLiked"/>, the ones that got a like in it, whenever they were written.</summary>
    Task<Page<LikedComment>> CommentsAsync(CompanyScope scope, VideoLikePeriod period, bool onlyLiked, ListAsked list, CancellationToken cancellationToken);

    /// <summary>Who liked one comment in the period; nobody when it is of none of these companies.</summary>
    Task<Page<CommentLiker>> OfCommentAsync(CompanyScope scope, long commentId, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken);

    /// <summary>Who watched a video, all the time: whoever has any of it watched, in any training.</summary>
    Task<Page<VideoWatcher>> WatchersAsync(CompanyScope scope, string video, ListAsked list, CancellationToken cancellationToken);
}
