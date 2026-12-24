using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfCommentReports(PlatformDbContext db) : ICommentReports
{
    public async Task<bool> TryAddAsync(CommentReport report, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO comments."CommentReports" ("Id", "TenantId", "CommentId", "ReporterId", "Category", "CreatedAt")
            VALUES ({report.Id}, {report.TenantId}, {report.CommentId}, {report.ReporterId}, {report.Category}, {report.CreatedAt})
            ON CONFLICT ("CommentId", "ReporterId") DO NOTHING
            """, cancellationToken) > 0;

    public Task<bool> ReviewedAsync(long commentId, CancellationToken cancellationToken) =>
        db.VideoCommentReports.AnyAsync(item => item.CommentId == commentId && item.ResolvedAt != null, cancellationToken);

    public Task SettleAllAsync(long commentId, Guid by, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.VideoCommentReports.Where(item => item.CommentId == commentId && item.ResolvedAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.ResolvedAt, now)
            .SetProperty(item => item.ResolvedBy, by), cancellationToken);
}
