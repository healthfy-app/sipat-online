using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfChatExportLog(PlatformDbContext db) : IChatExportLog
{
    private const string Operation = "Operação";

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
        var rows = await db.ChatExports.AsNoTracking().OfCompany(companyId).OrderByDescending(item => item.ExportedAt).Take(SipatOnline.Engagement.Domain.Chat.ChatLimits.ExportsShown).ToListAsync(cancellationToken);
        var ids = rows.Select(item => item.ExportedBy).Distinct().ToArray();
        var names = await db.Users.Where(user => ids.Contains(user.Id)).NamesAsync(cancellationToken);
        return rows.Select(item => new ChatExportLine(item.FromDate, item.ToDate, item.RequestedBy, item.Reason,
            item.MessageCount, item.Sha256, names.GetValueOrDefault(item.ExportedBy, Operation), item.ExportedAt)).ToArray();
    }
}
