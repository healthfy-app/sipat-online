using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The newest first, up to the last 500: the screen filters and searches among them.</summary>
public sealed class ListEntries(EntryDesk desk, ISiteEntryStore entries, ISiteMailDesk mails, TimeProvider clock) : IUseCase<ListEntriesQuery, EntryBook>
{
    private const int Latest = 500;

    public async Task<Result<EntryBook>> HandleAsync(ListEntriesQuery query, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<EntryBook>.Failure(EntryErrors.Forbidden);
        var orders = await entries.LatestAsync(Latest, cancellationToken);
        return Result<EntryBook>.Success(new EntryBook(mails.ChatAddress, [.. orders.Select(order => EntryLine.Of(order, clock))]));
    }
}
