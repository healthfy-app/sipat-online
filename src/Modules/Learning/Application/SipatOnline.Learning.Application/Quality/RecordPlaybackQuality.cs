using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>
/// Keeps how a video of the participant's own played, of one they can watch now. The company and the person come from the
/// session, never from the body.
/// </summary>
public sealed class RecordPlaybackQuality(AssignedLessons lessons, IPlaybackQualityStore store, TimeProvider clock)
    : IUseCase<RecordPlaybackQualityCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RecordPlaybackQualityCommand command, CancellationToken cancellationToken)
    {
        var lesson = await lessons.FindAsync(command.TrackId, command.Session.LessonId, cancellationToken);
        if (!lesson.IsSuccess) return lesson.Error;

        var report = PlaybackQualityReport.Create(
            command.Id, command.Session, command.Flow, command.Picture, command.Viewer, command.Delivery, clock.GetUtcNow());
        if (!report.IsSuccess) return report.Error;

        var (participantId, tenant) = lesson.Value.Participant;
        return await store.UpsertAsync(tenant.Value, participantId, report.Value, cancellationToken)
            ? Done.Success
            : PlaybackQualityReportErrors.Invalid;
    }
}
