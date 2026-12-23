using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// "Passar na frente": the subtitles, a translation or the dub of one video, already waiting in the queue, goes before
/// everything else.
/// </summary>
public sealed class PutInQueueFront(ICaptionJobs captionJobs, IDubJobs dubJobs, IVideoCaptionReads captions, TimeProvider clock)
    : IUseCase<PutInQueueFrontCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(PutInQueueFrontCommand command, CancellationToken cancellationToken)
    {
        var language = string.IsNullOrWhiteSpace(command.Language) ? CaptionLanguages.Portuguese : command.Language.Trim();
        var moved = command.Dub
            ? await MoveDubAsync(command.VideoId, language, cancellationToken)
            : await MoveCaptionsAsync(command.VideoId, language, cancellationToken);
        return moved
            ? Result<VideoCaptionState>.Success(await captions.StateAsync(command.VideoId, cancellationToken))
            : CaptionErrors.NotWaiting;
    }

    private async Task<bool> MoveCaptionsAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (await captionJobs.FindAsync(videoId, language, cancellationToken) is not { Status: CaptionStatus.Queued } caption) return false;
        caption.PutInFront(clock.GetUtcNow());
        await captionJobs.SaveAsync(cancellationToken);
        return true;
    }

    private async Task<bool> MoveDubAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (await dubJobs.FindAsync(videoId, language, cancellationToken) is not { Status: DubStatus.Queued } dub) return false;
        dub.PutInFront(clock.GetUtcNow());
        await dubJobs.SaveAsync(cancellationToken);
        return true;
    }
}
