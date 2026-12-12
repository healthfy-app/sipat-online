using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

public sealed class StartPlayback(AssignedLessons lessons, IVideoPlaybackProvider videoPlaybackProvider)
    : IUseCase<StartPlaybackCommand, PlaybackSession>
{
    public async Task<Result<PlaybackSession>> HandleAsync(StartPlaybackCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess)
        {
            return Result<PlaybackSession>.Failure(found.Error);
        }

        return await videoPlaybackProvider.CreateSessionAsync(
            found.Value.Lesson.ProviderAssetReference,
            found.Value.Participant.Id,
            found.Value.Lesson.LessonId,
            cancellationToken);
    }
}
