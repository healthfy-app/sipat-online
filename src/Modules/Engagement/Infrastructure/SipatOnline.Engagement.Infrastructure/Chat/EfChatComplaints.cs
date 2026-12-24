using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The reports in the database, of the company of the address only (the global filter).</summary>
public sealed class EfChatComplaints(PlatformDbContext db) : IChatComplaints
{
    public async Task<ChatComplaint?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.ChatReports.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row
            ? new ChatComplaint(row.Id, row.TenantId, row.MessageId, row.ReporterId, new ChatComplaintGrounds(row.Category, row.Reason), row.CreatedAt,
                new ChatComplaintDecision(row.ResolvedAt, row.ResolvedBy))
            : null;

    public async Task<bool> TryAddAsync(ChatComplaint complaint, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat."Reports" ("Id", "TenantId", "MessageId", "ReporterId", "Category", "Reason", "CreatedAt")
            VALUES ({complaint.Id}, {complaint.TenantId}, {complaint.MessageId}, {complaint.ReporterId}, {complaint.Category}, {complaint.Reason}, {complaint.CreatedAt})
            ON CONFLICT ("MessageId", "ReporterId") DO NOTHING
            """, cancellationToken) > 0;

    public Task<bool> ReviewedAsync(long messageId, CancellationToken cancellationToken) =>
        db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.ResolvedAt != null, cancellationToken);

    public Task<bool> OthersWaitAsync(long messageId, Guid except, CancellationToken cancellationToken) =>
        db.ChatReports.AnyAsync(item => item.MessageId == messageId && item.Id != except && item.ResolvedAt == null, cancellationToken);

    public async Task<bool> SettleAsync(ChatComplaint complaint, CancellationToken cancellationToken) =>
        await db.ChatReports.Where(item => item.Id == complaint.Id && item.ResolvedAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.ResolvedAt, complaint.ResolvedAt)
            .SetProperty(item => item.ResolvedBy, complaint.ResolvedBy), cancellationToken) > 0;

    public Task SettleAllAsync(long messageId, Guid by, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.ChatReports.Where(item => item.MessageId == messageId && item.ResolvedAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.ResolvedAt, now)
            .SetProperty(item => item.ResolvedBy, by), cancellationToken);
}
