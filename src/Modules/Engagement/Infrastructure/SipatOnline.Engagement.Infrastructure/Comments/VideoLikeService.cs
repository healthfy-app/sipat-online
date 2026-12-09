using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The likes of the videos: who has the training likes a video, takes it back, and may say why in a few words.</summary>
public sealed class VideoLikeService(PlatformDbContext db, CommentRules rules, TimeProvider clock) : IVideoLikes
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

    /// <summary>Likes the video or takes the like back (and its comment with it). Asking the same twice changes nothing.</summary>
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

    /// <summary>
    /// Keeps the comment of the like: a few words on why the person liked the video. Only who liked it writes one; it
    /// does not join the comments under the video.
    /// </summary>
    public async Task<Result<VideoLike>> CommentAsync(Guid trackId, Guid lessonId, string? text, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var viewer = found.Value;
        if (await rules.PlaceAsync(viewer, trackId, lessonId, token) is not { } place) return NoVideo();
        var tooLong = $"O comentário pode ter até {CommentRules.MaximumLength} caracteres.";
        if (text is { Length: > CommentRules.MaximumLength * 2 }) return CommentRules.Failure<VideoLike>("comments.too_long", tooLong);
        var body = TextGuard.Clean(text);
        if (body.Length == 0) return CommentRules.Failure<VideoLike>("comments.empty", "Escreva o comentário antes de enviar.");
        if (body.Length > CommentRules.MaximumLength) return CommentRules.Failure<VideoLike>("comments.too_long", tooLong);
        if (TextGuard.Refusal(body, "o comentário não aceita") is { } refusal) return CommentRules.Failure<VideoLike>("comments.unsafe", refusal);

        var saved = await Likes(viewer, place).Where(item => item.UserId == viewer.User)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Comment, body).SetProperty(item => item.CommentedAt, clock.GetUtcNow()), token);
        if (saved == 0) return CommentRules.Failure<VideoLike>("comments.not_found", "Curta o vídeo antes de comentar a curtida.");
        return Result<VideoLike>.Success(await StateAsync(viewer, place, token));
    }

    /// <summary>The videos of the person's trainings that they liked, by the lesson that shows them, with the comment of each like.</summary>
    public async Task<Result<IReadOnlyList<MyVideoReaction>>> MineAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<IReadOnlyList<MyVideoReaction>>.Failure(found.Error);
        var viewer = found.Value;
        var liked = await db.VideoLikes.AsNoTracking().Where(item => item.TenantId == viewer.Tenant && item.UserId == viewer.User)
            .OrderByDescending(item => item.LikedAt).Take(MineLimit)
            .Select(item => new { item.SipatEventId, item.VideoReference, item.Comment, item.CommentedAt }).ToListAsync(token);
        if (liked.Count == 0) return Result<IReadOnlyList<MyVideoReaction>>.Success([]);

        var byVideo = liked.ToDictionary(item => (item.SipatEventId, item.VideoReference));
        var references = liked.Select(item => item.VideoReference).Distinct().ToArray();
        var lessons = await (from assignment in db.LearningAssignments.AsNoTracking()
                             join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                             join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                             where assignment.TenantId == viewer.Tenant && assignment.ParticipantId == viewer.User && assignment.RevokedAt == null &&
                                 track.TenantId == viewer.Tenant && lesson.TenantId == viewer.Tenant && lesson.TrackId == track.Id &&
                                 references.Contains(lesson.ProviderAssetReference)
                             select new { lesson.Id, track.SipatEventId, lesson.ProviderAssetReference }).ToListAsync(token);
        var reactions = lessons
            .Where(lesson => byVideo.ContainsKey((lesson.SipatEventId, lesson.ProviderAssetReference)))
            .Select(lesson =>
            {
                var like = byVideo[(lesson.SipatEventId, lesson.ProviderAssetReference)];
                return new MyVideoReaction(lesson.Id, true, like.Comment, like.CommentedAt);
            })
            .DistinctBy(item => item.LessonId).ToArray();
        return Result<IReadOnlyList<MyVideoReaction>>.Success(reactions);
    }

    private async Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken token)
    {
        var likes = Likes(viewer, place);
        var count = await likes.CountAsync(token);
        var mine = count == 0 ? null : await likes.Where(item => item.UserId == viewer.User)
            .Select(item => new { item.Comment }).FirstOrDefaultAsync(token);
        return new VideoLike(mine is not null, count, mine?.Comment);
    }

    private IQueryable<VideoLikeEntity> Likes(CommentViewer viewer, CommentPlace place) => db.VideoLikes.AsNoTracking()
        .Where(item => item.TenantId == viewer.Tenant && item.SipatEventId == place.Training && item.VideoReference == place.Video);

    private static Result<VideoLike> NoVideo() =>
        CommentRules.Failure<VideoLike>("comments.not_found", "O vídeo não foi encontrado ou não está disponível para você.");
}
