using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Help;

public sealed class EfHelpEntryStore(PlatformDbContext db) : IHelpEntryStore
{
    public async Task<HelpEntry?> LastAsync(long requestId, CancellationToken cancellationToken) =>
        await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == requestId).OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken)
            is { } row ? HelpRequestRows.ToDomain(row) : null;

    public Task<int> CountAsync(long requestId, CancellationToken cancellationToken) => db.HelpMessages.CountAsync(item => item.RequestId == requestId, cancellationToken);

    public void Add(HelpEntry entry) => db.HelpMessages.Add(HelpRequestRows.NewRow(entry));

    public async Task<long> KeepAsync(HelpEntry entry, CancellationToken cancellationToken)
    {
        var row = HelpRequestRows.NewRow(entry);
        db.HelpMessages.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        return row.Id;
    }
}
