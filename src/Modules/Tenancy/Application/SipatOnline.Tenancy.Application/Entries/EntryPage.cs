using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Domain.Entries;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// A page of the entries with what the operation's screen shows around it: where a WhatsApp conversation with a buyer opens,
/// how many the search finds in each place, and the numbers of all of them.
/// </summary>
public sealed record EntryPage(string ChatAddress, Page<EntryLine> Lines, EntryCounts Counts, EntryNumbers Numbers);
