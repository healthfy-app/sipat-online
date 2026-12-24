using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>
/// A list of requests, as it is asked for. <paramref name="Statuses"/>: only these (none is every status).
/// <paramref name="OrderedFor"/>: the waiting ones come by who waits the longest; the others by what moved last.
/// <paramref name="Companies"/>: with the name of each one's company.
/// </summary>
public sealed record HelpList(HelpScope Scope, Guid? Company = null, bool? ToOperation = null, IReadOnlyCollection<HelpStatus>? Statuses = null,
    string? Subject = null, string? Search = null, HelpStatus? OrderedFor = null, bool Companies = false);
