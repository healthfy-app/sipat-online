using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Puts a video in the assuntos given and in no other.</summary>
public sealed class SetVideoSubjects(
    CatalogAccess access, IVideoLibraryReads library, ISubjectStore subjects, IVideoSubjectStore videos, AuditedChange changes)
    : IUseCase<SetVideoSubjectsCommand, VideoSubjects>
{
    public async Task<Result<VideoSubjects>> HandleAsync(SetVideoSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await library.FindAsync(command.VideoId, cancellationToken) is null) return VideoErrors.NotFound;
        var wanted = new VideoSubjects(command.VideoId, [.. (command.SubjectIds ?? []).Distinct()]);
        if (!await subjects.AllExistAsync(wanted.SubjectIds, cancellationToken)) return SubjectErrors.NotListed;
        return await changes.RunAsync(
            async token =>
            {
                await videos.SetAsync(wanted, token);
                return Result<VideoSubjects>.Success(wanted);
            },
            _ => access.Line("learning.platform_course.video_subjects_changed", "platform_course_video", command.VideoId),
            cancellationToken);
    }
}
