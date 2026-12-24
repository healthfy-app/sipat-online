using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Turns the Portuguese subtitles of a video off (the player stops showing them; the file stays) or back on.</summary>
public sealed class DisableCaptions(ICaptionJobs jobs, CaptionChanges changes, TimeProvider clock)
    : IUseCase<DisableCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(DisableCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (await jobs.FindAsync(command.VideoId, CaptionLanguages.Portuguese, cancellationToken) is not { Vtt: not null } caption) return CaptionErrors.NotMade;
        caption.SetDisabled(command.Disabled, clock.GetUtcNow());
        return await changes.SaveAsync(
            command.VideoId, CaptionLanguages.Portuguese, command.Disabled ? "learning.video_captions.turned_off" : "learning.video_captions.turned_on",
            jobs.SaveAsync, cancellationToken);
    }
}
