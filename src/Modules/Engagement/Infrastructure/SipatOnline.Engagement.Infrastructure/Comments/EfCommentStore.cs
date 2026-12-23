using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments in the database. Each one found or added keeps its row, which <see cref="Put"/> brings up to date.</summary>
public sealed class EfCommentStore(PlatformDbContext db, CommentReach reach) : ICommentStore
{
    private readonly Dictionary<long, VideoCommentEntity> rows = [];

    public async Task<CommentEntry?> FindAsync(long id, CancellationToken cancellationToken) =>
        await db.VideoComments.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? Held(row) : null;

    public async Task<CommentEntry?> FindModeratedAsync(CommentViewer viewer, long id, bool ownToo, CancellationToken cancellationToken)
    {
        var row = await reach.Reached(db.VideoComments, viewer).SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null && ownToo) row = await db.VideoComments.SingleOrDefaultAsync(item => item.Id == id && item.AuthorId == viewer.User, cancellationToken);
        return row is null ? null : Held(row);
    }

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
        rows[row.Id] = row;
    }

    public void Put(CommentEntry entry) => CommentRows.CopyTo(entry, rows[entry.Id]);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private CommentEntry Held(VideoCommentEntity row)
    {
        rows[row.Id] = row;
        return CommentRows.ToDomain(row);
    }
}
