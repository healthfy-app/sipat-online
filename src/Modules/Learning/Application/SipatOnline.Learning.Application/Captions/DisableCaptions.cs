using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Turns the subtitles of a video off (the player stops showing them; the file stays) or back on.</summary>
public sealed class DisableCaptions(ICaptionJobs jobs, IVideoCaptionReads captions, TimeProvider clock)
    : IUseCase<DisableCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(DisableCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (await jobs.FindAsync(command.VideoId, command.Language, cancellationToken) is not { Vtt: not null } caption) return CaptionErrors.NotMade;
        caption.SetDisabled(command.Disabled, clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return Result<VideoCaptionState>.Success(await captions.StateAsync(command.VideoId, cancellationToken));
    }
}
