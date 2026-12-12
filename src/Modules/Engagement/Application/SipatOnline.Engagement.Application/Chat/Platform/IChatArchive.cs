namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The messages of a company as the operation exports, preserves and releases them.</summary>
public interface IChatArchive
{
    Task<ChatArchiveCompany?> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    Task<int> CountAsync(ChatArchiveScope scope, CancellationToken cancellationToken);

    /// <summary>Keeps every message of the scope not kept yet, past its normal time.</summary>
    Task PreserveAsync(ChatArchiveScope scope, string reason, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChatArchiveRow>> RowsAsync(ChatArchiveScope scope, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, ChatArchivePerson>> PeopleAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Gives back to the normal time what was kept of the company in the stretch. Gives how many.</summary>
    Task<int> ReleaseAsync(Guid companyId, DateTimeOffset since, DateTimeOffset until, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
