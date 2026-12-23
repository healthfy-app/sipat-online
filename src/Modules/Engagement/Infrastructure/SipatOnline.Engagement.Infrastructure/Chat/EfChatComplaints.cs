using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The reports in the database, of the company of the address only (the global filter).</summary>
public sealed class EfChatComplaints(PlatformDbContext db) : IChatComplaints
{
    private readonly Dictionary<Guid, ChatReportEntity> rows = [];

    public async Task<ChatComplaint?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await db.ChatReports.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return null;
        rows[row.Id] = row;
        return new ChatComplaint(row.Id, row.TenantId, row.MessageId, row.ReporterId, row.Category, row.Reason, row.CreatedAt, row.ResolvedAt, row.ResolvedBy);
    }

    public Task<bool> ReportedByAsync(long messageId, Guid reporter, CancellationToken cancellationToken) =>
        db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.ReporterId == reporter, cancellationToken);

    public Task<bool> ReviewedAsync(long messageId, CancellationToken cancellationToken) =>
        db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.ResolvedAt != null, cancellationToken);

    public Task<bool> OthersWaitAsync(long messageId, Guid except, CancellationToken cancellationToken) =>
        db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.Id != except && item.ResolvedAt == null, cancellationToken);

    public async Task ResolveAsync(long messageId, Guid by, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var report in await db.ChatReports.Where(item => item.MessageId == messageId && item.ResolvedAt == null).ToListAsync(cancellationToken))
        {
            report.ResolvedAt = now;
            report.ResolvedBy = by;
        }
    }

    public void Add(ChatComplaint complaint) => db.ChatReports.Add(new ChatReportEntity
    {
        Id = complaint.Id,
        TenantId = complaint.TenantId,
        MessageId = complaint.MessageId,
        ReporterId = complaint.ReporterId,
        Category = complaint.Category,
        Reason = complaint.Reason,
        CreatedAt = complaint.CreatedAt
    });

    public void Put(ChatComplaint complaint)
    {
        var row = rows[complaint.Id];
        (row.ResolvedAt, row.ResolvedBy) = (complaint.ResolvedAt, complaint.ResolvedBy);
    }
}
