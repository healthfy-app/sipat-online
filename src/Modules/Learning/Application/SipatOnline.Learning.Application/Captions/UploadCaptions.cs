using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Subtitles written or corrected by a person, in any language: shown as they are and never replaced by the machine unless
/// someone asks.
/// </summary>
public sealed class UploadCaptions(
    ICaptionJobs jobs, CaptionChanges changes, CaptionQueueSettings settings, TimeProvider clock)
    : IUseCase<UploadCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(UploadCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (command.Language != CaptionLanguages.Portuguese && !CaptionLanguages.IsTranslation(command.Language)) return CaptionErrors.LanguageUnknown;
        using var reader = new StreamReader(command.Content);
        if (WebVtt.Normalize(await reader.ReadToEndAsync(cancellationToken)) is not { } vtt) return CaptionErrors.FileInvalid;
        if (!await jobs.IsOwnVideoAsync(command.VideoId, cancellationToken)) return CaptionErrors.VideoNotReady;

        var caption = await jobs.FindOrAddAsync(command.VideoId, command.Language, cancellationToken);
        caption.ReplaceByHand(vtt, clock.GetUtcNow());
        if (caption.FeedsTranslations)
        {
            // the corrected Portuguese is what the other languages are made from
            foreach (var other in settings.Languages)
                await jobs.QueueTranslationAsync(command.VideoId, other, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        return await changes.SaveAsync(command.VideoId, command.Language, "learning.video_captions.written", jobs.SaveAsync, cancellationToken);
    }
}
