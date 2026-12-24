using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments in the database. Other companies' comments are kept out by the global filter.</summary>
public sealed class EfCommentStore(PlatformDbContext db, CommentReach reach) : ICommentStore
{
    public async Task<CommentEntry?> FindAsync(long id, CancellationToken cancellationToken) =>
        await db.VideoComments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? CommentRows.ToDomain(row) : null;

    public async Task<CommentEntry?> FindModeratedAsync(CommentViewer viewer, long id, bool ownToo, CancellationToken cancellationToken)
    {
        var comments = db.VideoComments.AsNoTracking();
        var row = await reach.Reached(comments, viewer).SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null && ownToo) row = await comments.SingleOrDefaultAsync(item => item.Id == id && item.AuthorId == viewer.User, cancellationToken);
        return row is null ? null : CommentRows.ToDomain(row);
    }

    // its key stays as it is, so an answer, a like or a report of it being written at this moment does not wait
    public Task HoldAsync(long id, CancellationToken cancellationToken) =>
        db.VideoComments.FromSqlInterpolated($"""SELECT * FROM comments."Comments" WHERE "Id" = {id} FOR NO KEY UPDATE""")
            .Select(item => item.Id).ToListAsync(cancellationToken);

    public Task<bool> InSightAsync(long id, CancellationToken cancellationToken) =>
        db.VideoComments.AsNoTracking().AnyAsync(item => item.Id == id && item.RemovedAt == null && item.HiddenAt == null, cancellationToken);

    public async Task<CommentEntry?> RepeatedAsync(CommentEntry draft, DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.VideoComments.AsNoTracking()
            .Where(item => item.AuthorId == draft.AuthorId && item.SipatEventId == draft.TrainingId && item.VideoReference == draft.Video &&
                item.ParentId == draft.ParentId && item.Body == draft.Body && item.SentAt > since && item.RemovedAt == null && item.HiddenAt == null)
            .OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken) is { } row ? CommentRows.ToDomain(row) : null;

    public async Task AddAsync(CommentEntry entry, CancellationToken cancellationToken)
    {
        var row = CommentRows.NewRow(entry);
        db.VideoComments.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        entry.Numbered(row.Id);
    }

    public Task UpdateAsync(CommentEntry entry, CancellationToken cancellationToken) =>
        db.VideoComments.Where(item => item.Id == entry.Id).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.RemovedAt, entry.RemovedAt)
            .SetProperty(item => item.RemovedBy, entry.RemovedBy)
            .SetProperty(item => item.HiddenAt, entry.HiddenAt)
            .SetProperty(item => item.PreservedAt, entry.PreservedAt), cancellationToken);
}
