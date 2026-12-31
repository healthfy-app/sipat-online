using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The likes under the videos, as they are read. Other companies' likes are kept out by the global filter.</summary>
public sealed class EfVideoLikeQueries(PlatformDbContext db) : IVideoLikeQueries
{
    public async Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken cancellationToken)
    {
        var likes = db.VideoLikes.Under(place);
        var count = await likes.CountAsync(cancellationToken);
        var mine = count == 0 ? null : await likes.Where(item => item.UserId == viewer.User).Select(item => new { item.Comment }).FirstOrDefaultAsync(cancellationToken);
        return new VideoLike(mine is not null, count, mine?.Comment);
    }

    public async Task<IReadOnlyList<MyVideoReaction>> MineAsync(CommentViewer viewer, CancellationToken cancellationToken)
    {
        var liked = await db.VideoLikes.AsNoTracking().Where(item => item.UserId == viewer.User)
            .OrderByDescending(item => item.LikedAt).Take(CommentLimits.LikesOfPerson)
            .Select(item => new { item.SipatEventId, item.VideoReference, item.Comment, item.CommentedAt }).ToListAsync(cancellationToken);
        if (liked.Count == 0) return [];

        var byVideo = liked.ToDictionary(item => (item.SipatEventId, item.VideoReference));
        var references = liked.Select(item => item.VideoReference).Distinct().ToArray();
        var lessons = await (from assignment in db.LearningAssignments.AsNoTracking()
                             join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                             join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                             where assignment.ParticipantId == viewer.User && assignment.RevokedAt == null && lesson.TrackId == track.Id &&
                                 references.Contains(lesson.ProviderAssetReference)
                             select new { lesson.Id, track.SipatEventId, lesson.ProviderAssetReference }).ToListAsync(cancellationToken);
        return lessons
            .Where(lesson => byVideo.ContainsKey((lesson.SipatEventId, lesson.ProviderAssetReference)))
            .Select(lesson =>
            {
                var like = byVideo[(lesson.SipatEventId, lesson.ProviderAssetReference)];
                return new MyVideoReaction(lesson.Id, true, like.Comment, like.CommentedAt);
            })
            .DistinctBy(item => item.LessonId).ToArray();
    }
}
