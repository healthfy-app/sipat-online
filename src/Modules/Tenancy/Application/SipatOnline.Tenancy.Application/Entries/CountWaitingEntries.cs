using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>How many companies the operation has to decide about: the number beside the screen's name in the menu.</summary>
public sealed class CountWaitingEntries(EntryDesk desk, ISiteEntryStore entries) : IUseCase<CountWaitingEntriesQuery, int>
{
    public async Task<Result<int>> HandleAsync(CountWaitingEntriesQuery query, CancellationToken cancellationToken) =>
        desk.IsOperation
            ? Result<int>.Success(await entries.CountWaitingAsync(cancellationToken))
            : Result<int>.Failure(EntryErrors.Forbidden);
}
