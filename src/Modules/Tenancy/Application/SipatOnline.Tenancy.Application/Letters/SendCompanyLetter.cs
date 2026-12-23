using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>
/// The operation writes to one company. An e-mail goes to the queue in the same transaction that keeps the letter, and
/// leaves in seconds; a WhatsApp is opened by the operator, and here it is only written down.
/// </summary>
public sealed class SendCompanyLetter(
    ICurrentActor actor, ITenantContext tenantContext, ICompanyLetterStore letters, CompanyLetterOutbox outbox, ISiteMailPost post, TimeProvider clock)
    : IUseCase<SendCompanyLetterCommand, LastLetter>
{
    public async Task<Result<LastLetter>> HandleAsync(SendCompanyLetterCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return TenancyErrors.LetterForbidden;
        if (await letters.CompanyAsync(command.Draft.CompanyId, cancellationToken) is not { } company) return TenancyErrors.LetterCompanyNotFound;

        var checkedLetter = CompanyLetterRules.Check(command.Draft, company, actor.UserId ?? string.Empty, clock.GetUtcNow());
        if (!checkedLetter.IsSuccess) return checkedLetter.Error;
        var letter = checkedLetter.Value;
        // said now, instead of an e-mail that would wait for a server this environment does not have
        if (letter.Channel == LetterChannel.Email && !post.IsOn) return TenancyErrors.LetterMailOff;

        await outbox.KeepAsync(letter, cancellationToken);
        return Result<LastLetter>.Success(new LastLetter(letter.CompanyId, letter.WrittenAt, letter.Channel, letter.To));
    }
}
