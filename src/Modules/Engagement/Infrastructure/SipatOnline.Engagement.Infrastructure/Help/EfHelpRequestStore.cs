using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The requests in the database: of the company of the address, or of every one at the operation's (the global filter).</summary>
public sealed class EfHelpRequestStore(PlatformDbContext db, HelpReach reach) : IHelpRequestStore
{
    public async Task<HelpRequest?> FindAsync(HelpScope scope, long id, CancellationToken cancellationToken) =>
        await reach.Of(scope).AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? HelpRequestRows.ToDomain(row) : null;

    // its key stays as it is, so a message or a support request about it being written at this moment does not wait
    public async Task<HelpRequest?> HoldAsync(HelpScope scope, long id, CancellationToken cancellationToken) =>
        await reach.Of(scope, db.HelpRequests.FromSqlInterpolated($"""SELECT * FROM help."HelpRequests" WHERE "Id" = {id} FOR NO KEY UPDATE"""))
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken) is { } row ? HelpRequestRows.ToDomain(row) : null;

    public Task<bool> ExistsAsync(HelpScope scope, long id, CancellationToken cancellationToken) =>
        reach.Of(scope).AsNoTracking().AnyAsync(item => item.Id == id, cancellationToken);

    public async Task<HelpRequest?> RepeatedAsync(HelpRequest opening, string body, DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.HelpRequests.AsNoTracking().Where(item => item.RequesterId == opening.RequesterId && item.ToOperation == opening.ToOperation &&
                item.Status == HelpStatus.Waiting && item.OpenedAt > since && item.OriginId == opening.OriginId &&
                db.HelpMessages.Any(message => message.RequestId == item.Id && message.Body == body))
            .OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken) is { } row ? HelpRequestRows.ToDomain(row) : null;

    public Task<int> WaitingAsync(bool toOperation, Guid? requester, CancellationToken cancellationToken)
    {
        var waiting = db.HelpRequests.Where(item => item.ToOperation == toOperation && item.Status == HelpStatus.Waiting);
        if (requester is { } person) waiting = waiting.Where(item => item.RequesterId == person);
        return waiting.CountAsync(cancellationToken);
    }

    public async Task AddAsync(HelpRequest request, CancellationToken cancellationToken)
    {
        var row = HelpRequestRows.NewRow(request);
        db.HelpRequests.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        request.Numbered(row.Id);
    }

    public Task UpdateAsync(HelpRequest request, CancellationToken cancellationToken) =>
        db.HelpRequests.Where(item => item.Id == request.Id).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.Status, request.Status)
            .SetProperty(item => item.LastMessageAt, request.LastMessageAt)
            .SetProperty(item => item.WaitingSince, request.WaitingSince)
            .SetProperty(item => item.FirstAnsweredAt, request.FirstAnsweredAt)
            .SetProperty(item => item.ClosedAt, request.ClosedAt)
            .SetProperty(item => item.ClosedBy, request.ClosedBy)
            .SetProperty(item => item.LastAnswerId, request.LastAnswerId)
            .SetProperty(item => item.RequesterReadId, request.RequesterReadId)
            .SetProperty(item => item.ArticleId, request.ArticleId), cancellationToken);
}
