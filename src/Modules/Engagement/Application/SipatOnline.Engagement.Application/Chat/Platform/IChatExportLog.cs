namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The exports of each company, as the operation reads them back.</summary>
public interface IChatExportLog
{
    void Add(ChatExportRecord record);

    Task<IReadOnlyList<ChatExportLine>> ListAsync(Guid companyId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
