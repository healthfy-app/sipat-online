using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>What the companies asked the operation (or what their people asked them): a page of it, and how many there are of each.</summary>
public sealed record HelpOperationDesk(HelpOperationCounts Counts, IReadOnlyList<HelpCompany> Companies, IReadOnlyList<HelpRow> Items, bool More);
