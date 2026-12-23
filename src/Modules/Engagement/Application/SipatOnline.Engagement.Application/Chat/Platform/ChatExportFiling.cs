using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>
/// Makes the file of an export, in one transaction: keeps the messages when asked, writes them, records the file's code
/// and who made it, and writes it down in the audit trail.
/// </summary>
public sealed class ChatExportFiling(IChatArchive archive, IChatExportLog log, IChatSpreadsheet spreadsheet, AuditedChange changes, AuditLines lines, ChatOptions options)
{
    public Task<Result<ChatExportFile>> WriteAsync(ChatExportJob job, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var export = Guid.NewGuid();
        return changes.RunAsync(
            async token => Result<ChatExportFile>.Success(await MakeAsync(export, job, now, token)),
            _ => lines.OnExport(job.Preserve ? ChatAuditActions.ExportedAndPreserved : ChatAuditActions.Exported, job.Scope.CompanyId, export),
            cancellationToken);
    }

    private async Task<ChatExportFile> MakeAsync(Guid exportId, ChatExportJob job, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (job.Preserve) await archive.PreserveAsync(job.Scope, job.Order.PreservedReason, now, cancellationToken);
        var rows = await archive.RowsAsync(job.Scope, cancellationToken);
        var people = await archive.PeopleAsync(rows.SelectMany(item => new[] { item.AuthorId, item.RemovedBy ?? Guid.Empty }).Append(job.Operator).Distinct().ToArray(),
            cancellationToken);
        var sheets = new ChatExportSheets(job.Company, people, options.LocalOffset);
        var data = spreadsheet.Write(sheets.Identification(exportId, job.Group, job.Period, rows.Count, job.Order, job.Operator, now), sheets.Messages(rows));
        var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        await log.AddAsync(new ChatExportRecord(exportId, job.Scope.CompanyId, job.Scope.Unit, job.Scope.AllGroups, job.Period.From, job.Period.To,
            job.Order.RequestedBy, job.Order.Reason, rows.Count, hash, job.Operator, now), cancellationToken);
        return new ChatExportFile(data, $"chat-{job.Company.Key}-{job.Period.From:yyyy-MM-dd}-a-{job.Period.To:yyyy-MM-dd}.xlsx", hash);
    }
}
