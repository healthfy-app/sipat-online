using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The newest first, up to the last 500, for a screen that filters and searches among them by itself. It goes when the
/// screens ask for a page (<see cref="ReadEntryPage"/>).
/// </summary>
public sealed class ListEntries(EntryDesk desk, ISiteEntryStore entries, ISiteMailDesk mails, EntryLines lines) : IUseCase<ListEntriesQuery, EntryBook>
{
    private const int Latest = 500;

    public async Task<Result<EntryBook>> HandleAsync(ListEntriesQuery query, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return EntryErrors.Forbidden;
        var latest = await entries.PageAsync(new EntryFilter(), new PageRequest(0, Latest), Brasilia.DateOf(desk.Now), cancellationToken);
        return Result<EntryBook>.Success(new EntryBook(mails.ChatAddress, await lines.OfAsync(latest.Items, cancellationToken)));
    }
}
