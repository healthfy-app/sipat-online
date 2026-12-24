using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfChatExportLog(PlatformDbContext db) : IChatExportLog
{
    public Task AddAsync(ChatExportRecord record, CancellationToken cancellationToken)
    {
        db.ChatExports.Add(new ChatExportEntity
        {
            Id = record.Id,
            TenantId = record.CompanyId,
            UnitId = record.Unit,
            AllGroups = record.AllGroups,
            FromDate = record.From,
            ToDate = record.To,
            RequestedBy = record.RequestedBy,
            Reason = record.Reason,
            MessageCount = record.MessageCount,
            Sha256 = record.Sha256,
            ExportedBy = record.ExportedBy,
            ExportedAt = record.ExportedAt
        });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ChatExportLine>> ListAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var records = await db.ChatExports.AsNoTracking().OfCompany(companyId).OrderByDescending(item => item.ExportedAt).Take(ChatLimits.ExportsShown)
            .Select(item => new ChatExportRecord(item.Id, item.TenantId, item.UnitId, item.AllGroups, item.FromDate, item.ToDate, item.RequestedBy, item.Reason,
                item.MessageCount, item.Sha256, item.ExportedBy, item.ExportedAt)).ToListAsync(cancellationToken);
        var ids = records.Select(record => record.ExportedBy).Distinct().ToArray();
        var names = await db.Users.Where(user => ids.Contains(user.Id)).NamesAsync(cancellationToken);
        return records.Select(record => ChatExportView.Of(record, names.GetValueOrDefault(record.ExportedBy))).ToArray();
    }
}
