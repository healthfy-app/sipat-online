using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>
/// Someone liked a video of a training. Like the comments, it belongs to the video inside the training, not to the
/// lesson: a day published again keeps its likes. There is no dislike: a like taken back is simply gone.
/// </summary>
public sealed class VideoLikeEntity
{
    public Guid TenantId { get; set; }

    public Guid SipatEventId { get; set; }

    /// <summary>The video, as its lessons name it (see <c>LessonReference</c>).</summary>
    public string VideoReference { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTimeOffset LikedAt { get; set; }
}

public sealed class VideoLikeEntityConfiguration : IEntityTypeConfiguration<VideoLikeEntity>
{
    public void Configure(EntityTypeBuilder<VideoLikeEntity> builder)
    {
        builder.ToTable("VideoLikes", "comments");
        // the likes of a video in a company are counted by the start of the key; a second tap is the same row
        builder.HasKey(like => new { like.TenantId, like.SipatEventId, like.VideoReference, like.UserId });
        builder.Property(like => like.VideoReference).HasMaxLength(256).IsRequired();
        // what one person liked, for the marks on their list of videos
        builder.HasIndex(like => new { like.TenantId, like.UserId });
    }
}

/// <summary>
/// The like under a video. <paramref name="Count"/> is how many people of the company liked it.
/// <paramref name="CanComment"/>: the company has comments on and the person may write.
/// <paramref name="Commented"/>: the person already wrote under this video, so nobody asks them to.
/// </summary>
public sealed record VideoLike(bool Liked, int Count, bool CanComment, bool Commented);

/// <summary>What the person did on one of their videos: liked it, and the last thing they wrote under it.</summary>
public sealed record MyVideoReaction(Guid LessonId, bool Liked, string? Comment, DateTimeOffset? CommentedAt);

/// <summary>The likes of the videos: who has the training likes a video, takes it back, and sees how many liked it.</summary>
public sealed class VideoLikeService(PlatformDbContext db, CommentRules rules, TimeProvider clock)
{
    /// <summary>Enough for every video a person may have; the list of videos only marks them.</summary>
    private const int MineLimit = 1000;

    public async Task<Result<VideoLike>> GetAsync(Guid trackId, Guid lessonId, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var viewer = found.Value;
        if (await rules.PlaceAsync(viewer, trackId, lessonId, token) is not { } place) return NoVideo();
        return Result<VideoLike>.Success(await StateAsync(viewer, place, token));
    }

    /// <summary>Likes the video or takes the like back. Asking the same twice changes nothing.</summary>
    public async Task<Result<VideoLike>> SaveAsync(Guid trackId, Guid lessonId, bool liked, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var viewer = found.Value;
        if (await rules.PlaceAsync(viewer, trackId, lessonId, token) is not { } place) return NoVideo();
        if (liked)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO comments."VideoLikes" ("TenantId","SipatEventId","VideoReference","UserId","LikedAt")
                VALUES ({viewer.Tenant},{place.Training},{place.Video},{viewer.User},{clock.GetUtcNow()})
                ON CONFLICT DO NOTHING
                """, token);
        }
        else
        {
            await Likes(viewer, place).Where(item => item.UserId == viewer.User).ExecuteDeleteAsync(token);
        }

        return Result<VideoLike>.Success(await StateAsync(viewer, place, token));
    }

    /// <summary>The videos of the person's trainings that they liked or wrote under, by the lesson that shows them.</summary>
    public async Task<Result<IReadOnlyList<MyVideoReaction>>> MineAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<IReadOnlyList<MyVideoReaction>>.Failure(found.Error);
        var viewer = found.Value;
        var liked = await db.VideoLikes.AsNoTracking().Where(item => item.TenantId == viewer.Tenant && item.UserId == viewer.User)
            .OrderByDescending(item => item.LikedAt).Take(MineLimit)
            .Select(item => new { item.SipatEventId, item.VideoReference }).ToListAsync(token);
        // where the company has its comments off, nothing of them shows, not even one's own
        var written = viewer.Enabled
            ? await db.VideoComments.AsNoTracking().Where(item => item.TenantId == viewer.Tenant && item.AuthorId == viewer.User &&
                    item.RemovedAt == null && item.HiddenAt == null)
                .OrderByDescending(item => item.Id).Take(MineLimit)
                .Select(item => new { item.SipatEventId, item.VideoReference, item.Body, item.SentAt }).ToListAsync(token)
            : [];
        if (liked.Count == 0 && written.Count == 0) return Result<IReadOnlyList<MyVideoReaction>>.Success([]);

        var likedSet = liked.Select(item => (item.SipatEventId, item.VideoReference)).ToHashSet();
        // the newest comes first, so the first of each video is the last thing written under it
        var lastWords = written.GroupBy(item => (item.SipatEventId, item.VideoReference))
            .ToDictionary(group => group.Key, group => group.First());
        var references = likedSet.Select(item => item.VideoReference).Concat(lastWords.Keys.Select(item => item.VideoReference)).Distinct().ToArray();
        var lessons = await (from assignment in db.LearningAssignments.AsNoTracking()
                             join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                             join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                             where assignment.TenantId == viewer.Tenant && assignment.ParticipantId == viewer.User && assignment.RevokedAt == null &&
                                 track.TenantId == viewer.Tenant && lesson.TenantId == viewer.Tenant && lesson.TrackId == track.Id &&
                                 references.Contains(lesson.ProviderAssetReference)
                             select new { lesson.Id, track.SipatEventId, lesson.ProviderAssetReference }).ToListAsync(token);
        var reactions = lessons
            .Select(lesson =>
            {
                var key = (lesson.SipatEventId, lesson.ProviderAssetReference);
                var words = lastWords.GetValueOrDefault(key);
                return new MyVideoReaction(lesson.Id, likedSet.Contains(key), words?.Body, words?.SentAt);
            })
            .Where(item => item.Liked || item.Comment is not null)
            .DistinctBy(item => item.LessonId).ToArray();
        return Result<IReadOnlyList<MyVideoReaction>>.Success(reactions);
    }

    /// <summary>The likes and comments of one person, for the copy of their own data.</summary>
    public static Task<int> CountOfAsync(PlatformDbContext db, Guid userId, CancellationToken token) =>
        db.VideoLikes.AsNoTracking().CountAsync(item => item.UserId == userId, token);

    /// <summary>The likes of a training that is being deleted.</summary>
    public static Task<int> OfTrainingAsync(PlatformDbContext db, Guid tenantId, Guid trainingId, CancellationToken token) =>
        db.VideoLikes.Where(item => item.TenantId == tenantId && item.SipatEventId == trainingId).ExecuteDeleteAsync(token);

    private async Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken token)
    {
        var likes = Likes(viewer, place);
        var count = await likes.CountAsync(token);
        var liked = count > 0 && await likes.AnyAsync(item => item.UserId == viewer.User, token);
        var canComment = viewer.Enabled && !viewer.Muted;
        var commented = canComment && await db.VideoComments.AsNoTracking().AnyAsync(item => item.TenantId == viewer.Tenant &&
            item.SipatEventId == place.Training && item.VideoReference == place.Video && item.AuthorId == viewer.User && item.RemovedAt == null, token);
        return new VideoLike(liked, count, canComment, commented);
    }

    private IQueryable<VideoLikeEntity> Likes(CommentViewer viewer, CommentPlace place) => db.VideoLikes.AsNoTracking()
        .Where(item => item.TenantId == viewer.Tenant && item.SipatEventId == place.Training && item.VideoReference == place.Video);

    private static Result<VideoLike> NoVideo() =>
        CommentRules.Failure<VideoLike>("comments.not_found", "O vídeo não foi encontrado ou não está disponível para você.");
}
