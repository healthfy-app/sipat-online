using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The requests in the database. Each one found or added keeps its row, which <see cref="Put"/> brings up to date.</summary>
public sealed class EfHelpRequestStore(PlatformDbContext db, HelpReach reach) : IHelpRequestStore
{
    private readonly Dictionary<long, HelpRequestEntity> rows = [];

    public async Task<HelpRequest?> FindAsync(HelpScope scope, long id, CancellationToken cancellationToken) =>
        await reach.Of(scope).SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? Held(row) : null;

    public Task<bool> ExistsAsync(HelpScope scope, long id, CancellationToken cancellationToken) =>
        reach.Of(scope).AsNoTracking().AnyAsync(item => item.Id == id, cancellationToken);

    public async Task<HelpRequest?> RepeatedAsync(HelpRequest opening, string body, DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.HelpRequests.Where(item => item.RequesterId == opening.RequesterId && item.ToOperation == opening.ToOperation && item.Status == HelpStatus.Waiting &&
                item.OpenedAt > since && item.OriginId == opening.OriginId && db.HelpMessages.Any(message => message.RequestId == item.Id && message.Body == body))
            .OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken) is { } row ? Held(row) : null;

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
        rows[row.Id] = row;
    }

    public void Put(HelpRequest request) => HelpRequestRows.CopyTo(request, rows[request.Id]);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private HelpRequest Held(HelpRequestEntity row)
    {
        rows[row.Id] = row;
        return HelpRequestRows.ToDomain(row);
    }
}
