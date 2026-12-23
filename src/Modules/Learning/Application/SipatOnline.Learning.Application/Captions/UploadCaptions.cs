using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Subtitles written or corrected by a person, in any language: shown as they are and never replaced by the machine unless
/// someone asks.
/// </summary>
public sealed class UploadCaptions(
    ICaptionJobs jobs, ICaptionFileFormat format, IVideoCaptionReads captions, CaptionQueueSettings settings, TimeProvider clock)
    : IUseCase<UploadCaptionsCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(UploadCaptionsCommand command, CancellationToken cancellationToken)
    {
        if (command.Language != CaptionLanguages.Portuguese && !CaptionLanguages.IsTranslation(command.Language)) return CaptionErrors.LanguageUnknown;
        using var reader = new StreamReader(command.Content);
        // written again by us: the file is the player's, whatever the sender's editor did to its lines
        if (format.Normalize(await reader.ReadToEndAsync(cancellationToken)) is not { } vtt || !await jobs.IsOwnVideoAsync(command.VideoId, cancellationToken))
            return CaptionErrors.FileInvalid;

        var caption = await jobs.FindOrAddAsync(command.VideoId, command.Language, cancellationToken);
        caption.ReplaceByHand(vtt, clock.GetUtcNow());
        if (caption.FeedsTranslations)
        {
            // the corrected Portuguese is what the other languages are made from
            foreach (var other in settings.Languages)
                await jobs.QueueTranslationAsync(command.VideoId, other, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        await jobs.SaveAsync(cancellationToken);
        return Result<VideoCaptionState>.Success(await captions.StateAsync(command.VideoId, cancellationToken));
    }
}
