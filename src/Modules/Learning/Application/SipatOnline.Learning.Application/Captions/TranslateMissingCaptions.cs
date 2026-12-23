using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Every video still without a translation to a language goes to the queue.</summary>
public sealed class TranslateMissingCaptions(MissingTranslations missing, LibraryCaptionProgress progress, CaptionChanges changes)
    : IUseCase<TranslateMissingCaptionsCommand, MissingCaptionsAsked>
{
    public async Task<Result<MissingCaptionsAsked>> HandleAsync(TranslateMissingCaptionsCommand command, CancellationToken cancellationToken)
    {
        var asked = 0;
        await changes.OfQueueAsync("learning.video_captions.missing_requested", async token => asked = await missing.QueueAsync(command.Language, token),
            command.Language, cancellationToken);
        return Result<MissingCaptionsAsked>.Success(new MissingCaptionsAsked(asked, await progress.ReadAsync(cancellationToken)));
    }
}
