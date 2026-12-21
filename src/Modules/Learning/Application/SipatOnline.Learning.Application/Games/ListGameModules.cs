using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The whole library, with how many trainings use each game.</summary>
public sealed class ListGameModules(GameLibraryAccess access, IGameModuleStore store) : IUseCase<ListGameModulesQuery, IReadOnlyList<LibraryGameModule>>
{
    public async Task<Result<IReadOnlyList<LibraryGameModule>>> HandleAsync(ListGameModulesQuery command, CancellationToken cancellationToken)
    {
        var allowed = access.Operation();
        return allowed.IsSuccess
            ? Result<IReadOnlyList<LibraryGameModule>>.Success(await store.ListAsync(cancellationToken))
            : Result<IReadOnlyList<LibraryGameModule>>.Failure(allowed.Error);
    }
}
