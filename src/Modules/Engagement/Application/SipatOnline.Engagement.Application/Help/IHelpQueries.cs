using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>How the help is read: a conversation, the pages of a list, what is counted, and what the chat shows of it.</summary>
public interface IHelpQueries
{
    Task<HelpThread> ThreadAsync(HelpRequest request, HelpReader reader, CancellationToken cancellationToken);

    /// <summary>The page of a list that starts at <paramref name="offset"/>.</summary>
    Task<HelpRows> RowsAsync(HelpList list, int offset, CancellationToken cancellationToken);

    /// <summary>How many requests of each kind and status there are in reach, of one company only when it is given.</summary>
    Task<IReadOnlyList<HelpTally>> TallyAsync(HelpScope scope, Guid? company, CancellationToken cancellationToken);

    /// <summary>The companies that ever asked for help.</summary>
    Task<IReadOnlyList<HelpCompany>> CompaniesAsync(CancellationToken cancellationToken);

    /// <summary>How many support requests of every company wait for the operation.</summary>
    Task<int> WaitingAtOperationAsync(CancellationToken cancellationToken);

    /// <summary>What was asked since then, by subject and side.</summary>
    Task<IReadOnlyList<HelpAsked>> AskedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>The help as the chat of the company shows it to one of its people, or to the operation inside it.</summary>
    Task<ChatHelp> ChannelAsync(HelpViewer viewer, CancellationToken cancellationToken);
}
