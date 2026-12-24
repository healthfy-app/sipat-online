using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>Opens a video for who is about to watch it: where to play it from, until when, and the session that says how much was watched.</summary>
public sealed class StartPlayback(AssignedLessons lessons, IVideoPlaybackProvider videos) : IUseCase<StartPlaybackCommand, PlaybackSession>
{
    public async Task<Result<PlaybackSession>> HandleAsync(StartPlaybackCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var (participant, lesson) = found.Value;
        return await videos.CreateSessionAsync(lesson.ProviderAssetReference, participant.Id, lesson.LessonId, cancellationToken);
    }
}
