using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Letters;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>What a letter may carry.</summary>
public static class CompanyLetterRules
{
    private const int PhoneDigitsMin = 12;
    private const int PhoneDigitsMax = 13;

    /// <summary>The letter as it is kept, or what is wrong with it. A WhatsApp goes to the number with the country's code, digits only, and has no subject.</summary>
    public static Result<CompanyLetter> Check(CompanyLetterDraft draft, string author, DateTimeOffset now)
    {
        if (!Enum.TryParse<LetterChannel>(draft.Channel, ignoreCase: true, out var channel) || !Enum.IsDefined(channel))
            return Result<CompanyLetter>.Failure(TenancyErrors.LetterInvalid);
        var look = Enum.TryParse<MailLook>(draft.Look, ignoreCase: true, out var asked) && Enum.IsDefined(asked) ? asked : MailLook.Gray;

        var name = PlaceText.Clean(draft.CompanyName);
        var text = PlaceText.Clean(draft.Text);
        if (draft.CompanyId == Guid.Empty || name is null || name.Length > CompanyLetterLengths.CompanyName || text is null || text.Length > CompanyLetterLengths.Text)
            return Result<CompanyLetter>.Failure(TenancyErrors.LetterInvalid);

        var to = PlaceText.Clean(draft.To);
        var subject = PlaceText.Clean(draft.Subject);
        if (channel == LetterChannel.Email)
        {
            if (to is null || !QuoteRequestRules.IsEmail(to)) return Result<CompanyLetter>.Failure(TenancyErrors.LetterEmailInvalid);
            if (subject is null || subject.Length > CompanyLetterLengths.Subject) return Result<CompanyLetter>.Failure(TenancyErrors.LetterSubjectInvalid);
        }
        else if (to is null || to.Length is < PhoneDigitsMin or > PhoneDigitsMax || !to.All(char.IsAsciiDigit))
        {
            return Result<CompanyLetter>.Failure(TenancyErrors.LetterPhoneInvalid);
        }

        return Result<CompanyLetter>.Success(new CompanyLetter(
            Guid.CreateVersion7(), now, author, draft.CompanyId, name, draft.IsClient, channel, to, subject ?? string.Empty, text, look));
    }
}
