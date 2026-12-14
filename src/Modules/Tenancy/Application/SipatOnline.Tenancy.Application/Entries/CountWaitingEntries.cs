using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Entries;

public sealed class CountWaitingEntries(EntryDesk desk, ISiteEntryStore entries) : IUseCase<CountWaitingEntriesQuery, int>
{
    public async Task<Result<int>> HandleAsync(CountWaitingEntriesQuery query, CancellationToken cancellationToken) =>
        desk.IsOperation
            ? Result<int>.Success(await entries.CountWaitingAsync(cancellationToken))
            : Result<int>.Failure(EntryErrors.Forbidden);
}
