using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The requests, found and kept.</summary>
public interface IHelpRequestStore
{
    Task<HelpRequest?> FindAsync(HelpScope scope, long id, CancellationToken cancellationToken);

    /// <summary>The same, to change it: until the transaction ends nobody else does.</summary>
    Task<HelpRequest?> HoldAsync(HelpScope scope, long id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(HelpScope scope, long id, CancellationToken cancellationToken);

    /// <summary>
    /// The request the same person opened a moment ago, still waiting, about the same thing, with a message of these same
    /// words: the same request sent twice.
    /// </summary>
    Task<HelpRequest?> RepeatedAsync(HelpRequest opening, string body, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>How many wait for an answer: of the company on one side, or only of one person when <paramref name="requester"/> is given.</summary>
    Task<int> WaitingAsync(bool toOperation, Guid? requester, CancellationToken cancellationToken);

    /// <summary>Keeps a new request right away, and numbers it.</summary>
    Task AddAsync(HelpRequest request, CancellationToken cancellationToken);

    /// <summary>Keeps what changed in a request that was held.</summary>
    Task UpdateAsync(HelpRequest request, CancellationToken cancellationToken);
}
