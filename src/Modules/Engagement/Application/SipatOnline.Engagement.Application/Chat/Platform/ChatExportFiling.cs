using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>
/// Makes the file of an export, in one transaction: keeps the messages when asked, writes them, records the file's code
/// and who made it, and writes it down in the audit trail.
/// </summary>
public sealed class ChatExportFiling(IChatArchive archive, IChatExportLog log, IChatSpreadsheet spreadsheet, IApplicationUnitOfWork unitOfWork, ChatAudit audit,
    ChatOptions options)
{
    public async Task<ChatExportFile> WriteAsync(ChatExportJob job, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (job.Preserve) await archive.PreserveAsync(job.Scope, job.Order.PreservedReason, now, cancellationToken);
        var rows = await archive.RowsAsync(job.Scope, cancellationToken);
        var people = await archive.PeopleAsync(rows.SelectMany(item => new[] { item.AuthorId, item.RemovedBy ?? Guid.Empty }).Append(job.Operator).Distinct().ToArray(),
            cancellationToken);
        var exportId = Guid.NewGuid();
        var sheets = new ChatExportSheets(job.Company, people, options.LocalOffset);
        var data = spreadsheet.Write(sheets.Identification(exportId, job.Group, job.Period, rows.Count, job.Order, job.Operator, now), sheets.Messages(rows));
        var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        log.Add(new ChatExportRecord(exportId, job.Scope.CompanyId, job.Scope.Unit, job.Scope.AllGroups, job.Period.From, job.Period.To, job.Order.RequestedBy,
            job.Order.Reason, rows.Count, hash, job.Operator, now));
        await audit.OperationAsync(job.Scope.CompanyId, job.Preserve ? "chat.exported_and_preserved" : "chat.exported", "chat-export", exportId.ToString("D"), now,
            cancellationToken);
        await log.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ChatExportFile(data, $"chat-{job.Company.Key}-{job.Period.From:yyyy-MM-dd}-a-{job.Period.To:yyyy-MM-dd}.xlsx", hash);
    }
}
