namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The exports of each company, as the operation reads them back.</summary>
public interface IChatExportLog
{
    /// <summary>Kept with the transaction the export is made in.</summary>
    Task AddAsync(ChatExportRecord record, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChatExportLine>> ListAsync(Guid companyId, CancellationToken cancellationToken);
}
