using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfCommentReports(PlatformDbContext db) : ICommentReports
{
    public Task<bool> ReportedByAsync(long commentId, Guid reporter, CancellationToken cancellationToken) =>
        db.VideoCommentReports.AnyAsync(item => item.CommentId == commentId && item.ReporterId == reporter, cancellationToken);

    public Task<bool> ReviewedAsync(long commentId, CancellationToken cancellationToken) =>
        db.VideoCommentReports.AnyAsync(item => item.CommentId == commentId && item.ResolvedAt != null, cancellationToken);

    public void Add(CommentReport report) => db.VideoCommentReports.Add(new VideoCommentReportEntity
    {
        Id = report.Id,
        TenantId = report.TenantId,
        CommentId = report.CommentId,
        ReporterId = report.ReporterId,
        Category = report.Category,
        CreatedAt = report.CreatedAt
    });

    public async Task ResolveAsync(long commentId, Guid by, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var report in await db.VideoCommentReports.Where(item => item.CommentId == commentId && item.ResolvedAt == null).ToListAsync(cancellationToken))
        {
            report.ResolvedAt = now;
            report.ResolvedBy = by;
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // the same person reported it twice at the same moment: the other one is kept, with all it does
        }
    }
}
