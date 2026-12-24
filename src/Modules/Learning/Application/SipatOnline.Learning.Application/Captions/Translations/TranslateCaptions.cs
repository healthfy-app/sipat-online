using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>
/// Puts the translation of one video in the queue (again, when it has one: the old one stays until the new one, and a
/// corrected one is given up). It is made from the Portuguese subtitles.
/// </summary>
public sealed class TranslateCaptions(ICaptionJobs jobs, CaptionStates states, CaptionChanges changes, TimeProvider clock)
    : IUseCase<TranslateCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(TranslateCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (!CaptionLanguages.IsTranslation(command.Language) || !await jobs.HasReadyPortugueseAsync(command.VideoId, cancellationToken))
            return CaptionErrors.NothingToTranslate;
        // one turned off stays off: nothing was asked for, so nothing is said in the history
        if (!await jobs.QueueTranslationAsync(command.VideoId, command.Language, keepRevised: false, clock.GetUtcNow(), cancellationToken))
            return Result<VideoCaptionState>.Success(await states.OfAsync(command.VideoId, cancellationToken));
        return await changes.SaveAsync(
            command.VideoId, command.Language, "learning.video_captions.translation_requested", jobs.SaveAsync, cancellationToken);
    }
}
