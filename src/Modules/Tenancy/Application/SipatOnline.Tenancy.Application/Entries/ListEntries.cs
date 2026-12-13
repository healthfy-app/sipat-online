using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The newest first, up to the last 500: the screen filters and searches among them.</summary>
public sealed class ListEntries(EntryDesk desk, ISiteEntryStore entries, TimeProvider clock) : IUseCase<ListEntriesQuery, IReadOnlyList<EntryLine>>
{
    private const int Latest = 500;

    public async Task<Result<IReadOnlyList<EntryLine>>> HandleAsync(ListEntriesQuery query, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<IReadOnlyList<EntryLine>>.Failure(EntryErrors.Forbidden);
        var orders = await entries.LatestAsync(Latest, cancellationToken);
        return Result<IReadOnlyList<EntryLine>>.Success([.. orders.Select(order => EntryLine.Of(order, clock))]);
    }
}
