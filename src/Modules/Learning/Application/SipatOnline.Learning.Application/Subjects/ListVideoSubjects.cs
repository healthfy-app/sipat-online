using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The videos of the library that are in some assunto, and in which ones.</summary>
public sealed class ListVideoSubjects(CatalogAccess access, IVideoSubjectStore videos)
    : IUseCase<ListVideoSubjectsQuery, IReadOnlyList<VideoSubjects>>
{
    public async Task<Result<IReadOnlyList<VideoSubjects>>> HandleAsync(ListVideoSubjectsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<VideoSubjects>>.Success(await videos.ListAsync(cancellationToken));
    }
}
