using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>What the people of the company asked: a page of it, and how many there are of each.</summary>
public sealed record HelpDesk(bool Operation, HelpCounts Counts, IReadOnlyList<HelpRow> Items, bool More);
