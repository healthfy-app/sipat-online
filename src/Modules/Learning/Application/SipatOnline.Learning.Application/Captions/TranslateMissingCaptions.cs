using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Every video still without a translation to a language goes to the queue.</summary>
public sealed class TranslateMissingCaptions(MissingTranslations missing, LibraryCaptionProgress progress)
    : IUseCase<TranslateMissingCaptionsCommand, MissingCaptionsAsked>
{
    public async Task<Result<MissingCaptionsAsked>> HandleAsync(TranslateMissingCaptionsCommand command, CancellationToken cancellationToken)
    {
        var asked = await missing.QueueAsync(command.Language, cancellationToken);
        return Result<MissingCaptionsAsked>.Success(new MissingCaptionsAsked(asked, await progress.ReadAsync(cancellationToken)));
    }
}
