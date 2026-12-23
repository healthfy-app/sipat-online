using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>The ready programs of the operation, by name.</summary>
public sealed class ListSipatPrograms(CatalogAccess access, ISipatProgramStore programs) : IUseCase<ListSipatProgramsQuery, IReadOnlyList<SipatProgram>>
{
    public async Task<Result<IReadOnlyList<SipatProgram>>> HandleAsync(ListSipatProgramsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<SipatProgram>>.Success(await programs.ListAsync(cancellationToken));
    }
}
