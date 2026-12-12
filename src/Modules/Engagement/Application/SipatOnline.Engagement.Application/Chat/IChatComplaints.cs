using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What was reported about the messages. Each one found keeps its row, which <see cref="Put"/> brings up to date.</summary>
public interface IChatComplaints
{
    Task<ChatComplaint?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ReportedByAsync(long messageId, Guid reporter, CancellationToken cancellationToken);

    /// <summary>The moderation already decided on a report of this message.</summary>
    Task<bool> ReviewedAsync(long messageId, CancellationToken cancellationToken);

    /// <summary>Another report of the message still waits.</summary>
    Task<bool> OthersWaitAsync(long messageId, Guid except, CancellationToken cancellationToken);

    /// <summary>Ends what waits about the message, for the next save.</summary>
    Task ResolveAsync(long messageId, Guid by, DateTimeOffset now, CancellationToken cancellationToken);

    void Add(ChatComplaint complaint);

    void Put(ChatComplaint complaint);
}
