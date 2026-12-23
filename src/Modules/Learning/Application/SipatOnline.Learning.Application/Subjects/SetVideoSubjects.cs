using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Puts a video in the assuntos given and in no other.</summary>
public sealed class SetVideoSubjects(CatalogAccess access, IVideoLibraryReads library, ISubjectStore subjects, IVideoSubjectStore videos)
    : IUseCase<SetVideoSubjectsCommand, VideoSubjects>
{
    public async Task<Result<VideoSubjects>> HandleAsync(SetVideoSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await library.FindAsync(command.VideoId, cancellationToken) is null) return VideoErrors.NotFound;
        var wanted = new VideoSubjects(command.VideoId, [.. (command.SubjectIds ?? []).Distinct()]);
        if (!await subjects.AllExistAsync(wanted.SubjectIds, cancellationToken)) return SubjectErrors.NotListed;
        await videos.SetAsync(wanted, cancellationToken);
        return Result<VideoSubjects>.Success(wanted);
    }
}
