using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Learning.Application;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>How long a comment is kept: the same time as the chat's messages.</summary>
public static class CommentRetention
{
    /// <summary>The comments past their time, with their answers, except where one of them is kept as evidence.</summary>
    public static Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var limit = now - SipatOnline.Infrastructure.Chat.ChatStorage.Kept;
        return DeleteAsync(db, db.VideoComments.Where(item => item.SentAt < limit), token);
    }

    /// <summary>The comments and likes of a training that is being deleted; what is kept as evidence stays.</summary>
    public static async Task<int> OfTrainingAsync(PlatformDbContext db, Guid tenantId, Guid trainingId, CancellationToken token) =>
        await DeleteAsync(db, db.VideoComments.Where(item => item.TenantId == tenantId && item.SipatEventId == trainingId), token) +
        await VideoLikeQueries.OfTrainingAsync(db, tenantId, trainingId, token);

    private static Task<int> DeleteAsync(PlatformDbContext db, IQueryable<VideoCommentEntity> comments, CancellationToken token) =>
        comments.Where(item => item.ParentId == null && item.PreservedAt == null &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && reply.PreservedAt != null)).ExecuteDeleteAsync(token);
}
