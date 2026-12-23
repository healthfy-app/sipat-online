using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Pauses or resumes the queue of the subtitles, which is the dubs' too.</summary>
public sealed class PauseCaptions(ICaptionQueueStore queue, LibraryCaptionProgress progress, TimeProvider clock)
    : IUseCase<PauseCaptionsCommand, VideoCaptionProgress>
{
    public async Task<Result<VideoCaptionProgress>> HandleAsync(PauseCaptionsCommand command, CancellationToken cancellationToken)
    {
        await queue.SetPausedAsync(command.Paused, clock.GetUtcNow(), cancellationToken);
        return Result<VideoCaptionProgress>.Success(await progress.ReadAsync(cancellationToken));
    }
}
