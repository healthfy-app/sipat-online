using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>The likes read or taken away by those outside the comments: the copy of one's data, a training deleted.</summary>
public static class VideoLikeQueries
{
    /// <summary>What a person liked and wrote on their likes, for the copy of their own data.</summary>
    public static async Task<SipatOnline.Identity.Application.Profile.PersonalLikes> OfPersonAsync(PlatformDbContext db, Guid userId, CancellationToken token) => new(
        await db.VideoLikes.AsNoTracking().CountAsync(item => item.UserId == userId, token),
        await db.VideoLikes.AsNoTracking().Where(item => item.UserId == userId && item.Comment != null)
            .OrderBy(item => item.CommentedAt).Select(item => new SipatOnline.Identity.Application.Profile.PersonalLikeComment(item.CommentedAt, item.Comment)).ToListAsync(token));

    /// <summary>The likes of a training that is being deleted.</summary>
    public static Task<int> OfTrainingAsync(PlatformDbContext db, Guid tenantId, Guid trainingId, CancellationToken token) =>
        db.VideoLikes.Where(item => item.TenantId == tenantId && item.SipatEventId == trainingId).ExecuteDeleteAsync(token);
}
