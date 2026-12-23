using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>The likes read by those outside the comments: the copy of one's data.</summary>
public static class VideoLikeQueries
{
    /// <summary>What a person liked and wrote on their likes, for the copy of their own data.</summary>
    public static async Task<SipatOnline.Identity.Application.Profile.PersonalLikes> OfPersonAsync(PlatformDbContext db, Guid userId, CancellationToken token) => new(
        await db.VideoLikes.AsNoTracking().CountAsync(item => item.UserId == userId, token),
        await db.VideoLikes.AsNoTracking().Where(item => item.UserId == userId && item.Comment != null)
            .OrderBy(item => item.CommentedAt).Select(item => new SipatOnline.Identity.Application.Profile.PersonalLikeComment(item.CommentedAt, item.Comment)).ToListAsync(token));
}
