using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The list of assuntos, by name.</summary>
public sealed class ListSubjects(CatalogAccess access, ISubjectStore subjects) : IUseCase<ListSubjectsQuery, IReadOnlyList<VideoSubject>>
{
    public async Task<Result<IReadOnlyList<VideoSubject>>> HandleAsync(ListSubjectsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<VideoSubject>>.Success(await subjects.ListAsync(cancellationToken));
    }
}
