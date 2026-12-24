using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Many videos at once: the assuntos checked come in, the unchecked ones leave, and the rest stays as it was.</summary>
public sealed class ChangeVideosSubjects(CatalogAccess access, ISubjectStore subjects, IVideoSubjectStore videos, AuditedChange changes)
    : IUseCase<ChangeVideosSubjectsCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeVideosSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var asked = BulkVideoChange.Of(command.VideoIds, command.Add, command.Remove);
        if (!asked.IsSuccess) return asked.Error;
        if (!await subjects.AllExistAsync(asked.Value.Add, cancellationToken)) return SubjectErrors.NotListed;

        var changed = await changes.RunAsync(
            async token => Result<IReadOnlyList<ChangedVideo>>.Success(await videos.ChangeAsync(asked.Value, token)),
            many => [.. many.Select(video =>
                access.Line("learning.platform_course.video_subjects_changed", "platform_course_video", video.VideoId, video.Told()))],
            cancellationToken);
        return changed.AsDone();
    }
}
