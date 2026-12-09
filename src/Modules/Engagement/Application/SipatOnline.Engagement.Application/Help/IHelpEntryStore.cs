using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The messages of the requests.</summary>
public interface IHelpEntryStore
{
    Task<HelpEntry?> LastAsync(long requestId, CancellationToken cancellationToken);

    Task<int> CountAsync(long requestId, CancellationToken cancellationToken);

    /// <summary>A message for the next save of the requests.</summary>
    void Add(HelpEntry entry);

    /// <summary>Keeps a message right away, with everything else pending, and gives its number.</summary>
    Task<long> KeepAsync(HelpEntry entry, CancellationToken cancellationToken);
}
