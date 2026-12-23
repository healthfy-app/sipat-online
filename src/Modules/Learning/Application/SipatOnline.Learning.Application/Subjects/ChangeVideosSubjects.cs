using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Many videos at once: the assuntos checked come in, the unchecked ones leave, and the rest stays as it was.</summary>
public sealed class ChangeVideosSubjects(CatalogAccess access, ISubjectStore subjects, IVideoSubjectStore videos, AuditedChange changes)
    : IUseCase<ChangeVideosSubjectsCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeVideosSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!await subjects.AllExistAsync(command.Change.Add, cancellationToken)) return SubjectErrors.NotListed;
        return await changes.RunAsync(
            async token =>
            {
                await videos.ChangeAsync(command.Change, token);
                return Done.Success;
            },
            _ => access.Line("learning.platform_course.video_subjects_changed", "platform_course_video", command.Change.VideoIds, "videos"),
            cancellationToken);
    }
}
