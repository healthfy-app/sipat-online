using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfChatExportLog(PlatformDbContext db) : IChatExportLog
{
    private const string Operation = "Operação";

    public void Add(ChatExportRecord record) => db.ChatExports.Add(new ChatExportEntity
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

    public async Task<IReadOnlyList<ChatExportLine>> ListAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var rows = await db.ChatExports.AsNoTracking().Where(item => item.TenantId == companyId).OrderByDescending(item => item.ExportedAt).Take(SipatOnline.Engagement.Domain.Chat.ChatLimits.ExportsShown).ToListAsync(cancellationToken);
        var ids = rows.Select(item => item.ExportedBy).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.DisplayName, cancellationToken);
        return rows.Select(item => new ChatExportLine(item.FromDate, item.ToDate, item.RequestedBy, item.Reason,
            item.MessageCount, item.Sha256, names.GetValueOrDefault(item.ExportedBy, Operation), item.ExportedAt)).ToArray();
    }

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
