using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Every video still without a translation to a language goes to the queue.</summary>
public sealed class TranslateMissingCaptions(
    MissingTranslations missing, LibraryCaptionProgress progress, CatalogAccess access, AuditedChange changes)
    : IUseCase<TranslateMissingCaptionsCommand, MissingCaptionsAsked>
{
    public async Task<Result<MissingCaptionsAsked>> HandleAsync(TranslateMissingCaptionsCommand command, CancellationToken cancellationToken)
    {
        var asked = CaptionLanguages.IsTranslation(command.Language) ? await QueueAsync(command.Language, cancellationToken) : 0;
        return Result<MissingCaptionsAsked>.Success(new MissingCaptionsAsked(asked, await progress.ReadAsync(cancellationToken)));
    }

    private async Task<int> QueueAsync(string language, CancellationToken cancellationToken)
    {
        var queued = await changes.RunAsync(
            async token => Result<int>.Success(await missing.QueueAsync(language, token)),
            videos => videos == 0
                ? []
                : [access.Line("learning.video_captions.missing_requested", "caption_queue", "library", $"{language} · {videos} {(videos == 1 ? "vídeo" : "vídeos")}")],
            cancellationToken);
        return queued.Value;
    }
}
