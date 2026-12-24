using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Contacts;

namespace SipatOnline.Tenancy.Domain.Letters;

/// <summary>What a letter may carry.</summary>
public static class CompanyLetterRules
{
    private const int PhoneDigitsMin = 12;
    private const int PhoneDigitsMax = 13;

    /// <summary>The letter as it is kept, or what is wrong with it. A WhatsApp goes to the number with the country's code, digits only, and has no subject.</summary>
    public static Result<CompanyLetter> Check(CompanyLetterDraft draft, LetterCompany company, string author, DateTimeOffset now)
    {
        if (Choice.Of<LetterChannel>(draft.Channel) is not { } channel)
            return Result<CompanyLetter>.Failure(CompanyLetterErrors.Invalid);
        var look = Choice.Of<MailLook>(draft.Look) ?? MailLook.Gray;

        var text = PlaceText.Clean(draft.Text);
        if (text is null || text.Length > CompanyLetterLengths.Text)
            return Result<CompanyLetter>.Failure(CompanyLetterErrors.Invalid);

        var to = PlaceText.Clean(draft.To);
        var subject = PlaceText.Clean(draft.Subject);
        if (channel == LetterChannel.Email)
        {
            if (to is null || !ContactRules.IsEmail(to)) return Result<CompanyLetter>.Failure(CompanyLetterErrors.EmailInvalid);
            if (subject is null || subject.Length > CompanyLetterLengths.Subject) return Result<CompanyLetter>.Failure(CompanyLetterErrors.SubjectInvalid);
        }
        else if (to is null || to.Length is < PhoneDigitsMin or > PhoneDigitsMax || !to.All(char.IsAsciiDigit))
        {
            return Result<CompanyLetter>.Failure(CompanyLetterErrors.PhoneInvalid);
        }

        return Result<CompanyLetter>.Success(new CompanyLetter(
            Guid.CreateVersion7(), now, author, draft.CompanyId, company.Name, company.IsClient, channel, to, subject ?? string.Empty, text, look));
    }
}
