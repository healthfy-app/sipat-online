using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>
/// "Passar na frente": the subtitles, a translation or the dub of one video, already waiting in the queue, goes before
/// everything else.
/// </summary>
public sealed class PutInQueueFront(ICaptionJobs captionJobs, IDubJobs dubJobs, CaptionChanges changes, TimeProvider clock)
    : IUseCase<PutInQueueFrontCommand, VideoCaptionState>
{
    public Task<Result<VideoCaptionState>> HandleAsync(PutInQueueFrontCommand command, CancellationToken cancellationToken)
    {
        var language = string.IsNullOrWhiteSpace(command.Language) ? CaptionLanguages.Portuguese : command.Language.Trim();
        return command.Dub
            ? MoveDubAsync(command.VideoId, language, cancellationToken)
            : MoveCaptionsAsync(command.VideoId, language, cancellationToken);
    }

    private async Task<Result<VideoCaptionState>> MoveCaptionsAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (await captionJobs.FindAsync(videoId, language, cancellationToken) is not { Status: CaptionStatus.Queued } caption)
            return CaptionErrors.NotWaiting;
        caption.PutInFront(clock.GetUtcNow());
        return await changes.SaveAsync(videoId, language, "learning.video_captions.put_in_front", captionJobs.SaveAsync, cancellationToken);
    }

    private async Task<Result<VideoCaptionState>> MoveDubAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (await dubJobs.FindAsync(videoId, language, cancellationToken) is not { Status: DubStatus.Queued } dub) return CaptionErrors.NotWaiting;
        dub.PutInFront(clock.GetUtcNow());
        return await changes.SaveAsync(videoId, language, "learning.video_dub.put_in_front", dubJobs.SaveAsync, cancellationToken);
    }
}
