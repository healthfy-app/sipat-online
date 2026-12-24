using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Application.Help.Requests;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>How the help is read: a conversation, the pages of a list, and what is counted.</summary>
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

    /// <summary>What moves in what someone answers and in what they asked (null: they do not do it), counted in one reading.</summary>
    Task<HelpNews> NewsAsync(HelpScope? answering, HelpScope? asking, CancellationToken cancellationToken);
}
