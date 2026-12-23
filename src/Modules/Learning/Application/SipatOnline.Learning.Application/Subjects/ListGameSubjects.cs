using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The games of the library that are in some assunto, and in which ones.</summary>
public sealed class ListGameSubjects(CatalogAccess access, IGameSubjectStore games) : IUseCase<ListGameSubjectsQuery, IReadOnlyList<GameSubjects>>
{
    public async Task<Result<IReadOnlyList<GameSubjects>>> HandleAsync(ListGameSubjectsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<GameSubjects>>.Success(await games.ListAsync(cancellationToken));
    }
}
