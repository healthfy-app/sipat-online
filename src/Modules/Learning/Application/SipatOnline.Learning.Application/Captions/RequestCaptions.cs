using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Puts one video at the front of the queue (again, if it already has subtitles: they stay until the new ones).</summary>
public sealed class RequestCaptions(ICaptionJobs jobs, CaptionChanges changes, TimeProvider clock)
    : IUseCase<RequestCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(RequestCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (!await jobs.IsReadyVideoAsync(command.VideoId, cancellationToken)) return CaptionErrors.VideoNotReady;
        var caption = await jobs.FindOrAddAsync(command.VideoId, CaptionLanguages.Portuguese, cancellationToken);
        caption.Ask(clock.GetUtcNow());
        return await changes.SaveAsync(
            command.VideoId, CaptionLanguages.Portuguese, "learning.video_captions.requested", jobs.SaveAsync, cancellationToken);
    }
}
