using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Puts the translation of one video in the queue (again, when it has one: the old one stays until the new one, and a
/// corrected one is given up). It is made from the Portuguese subtitles.
/// </summary>
public sealed class TranslateCaptions(ICaptionJobs jobs, CaptionChanges changes, TimeProvider clock)
    : IUseCase<TranslateCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(TranslateCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (!CaptionLanguages.IsTranslation(command.Language) || !await jobs.HasReadyPortugueseAsync(command.VideoId, cancellationToken))
            return CaptionErrors.NothingToTranslate;
        await jobs.QueueTranslationAsync(command.VideoId, command.Language, keepRevised: false, clock.GetUtcNow(), cancellationToken);
        return await changes.SaveAsync(
            command.VideoId, command.Language, "learning.video_captions.translation_requested", jobs.SaveAsync, cancellationToken);
    }
}
