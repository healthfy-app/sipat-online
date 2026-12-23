using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Pauses or resumes the queue of the subtitles, which is the dubs' too.</summary>
public sealed class PauseCaptions(ICaptionQueueStore queue, LibraryCaptionProgress progress, CaptionChanges changes, TimeProvider clock)
    : IUseCase<PauseCaptionsCommand, VideoCaptionProgress>
{
    public async Task<Result<VideoCaptionProgress>> HandleAsync(PauseCaptionsCommand command, CancellationToken cancellationToken)
    {
        await changes.OfQueueAsync(command.Paused ? "learning.caption_queue.paused" : "learning.caption_queue.resumed",
            token => queue.SetPausedAsync(command.Paused, clock.GetUtcNow(), token), null, cancellationToken);
        return Result<VideoCaptionProgress>.Success(await progress.ReadAsync(cancellationToken));
    }
}
