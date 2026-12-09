using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>What a line says, standardized: the registration, phone and e-mail as they are kept, and the name as it is written.</summary>
public sealed record SheetLine(string? Registration, string? Phone, string? Email, string? Name)
{
    private const int MaximumEmailLength = 256;

    /// <summary>U+FFFD, what a decoder leaves where a byte did not make sense (a Windows-1252 "í" read as UTF-8).</summary>
    private const char ReplacementCharacter = (char)0xFFFD;

    /// <summary>A sheet read in the wrong encoding, or numbers Excel turned into 1,23E+10, would be saved wrong: such a line is refused.</summary>
    public static Result<SheetLine> Read(ImportRow row)
    {
        if (new[] { row.Name, row.Login, row.RegistrationNumber, row.Email, row.Phone, row.Unit, row.Sector, row.Password }
            .Any(value => value?.Contains(ReplacementCharacter) == true))
            return Result<SheetLine>.Failure(ImportLineErrors.Unreadable);
        if (ProfileText.IsScientificNotation(row.Login)) return Result<SheetLine>.Failure(ImportLineErrors.LoginInScientificNotation);
        var registration = ProfileText.RegistrationNumber(row.RegistrationNumber);
        if (!registration.IsSuccess) return Result<SheetLine>.Failure(registration.Error);
        var phone = ProfileText.Phone(row.Phone);
        if (!phone.IsSuccess) return Result<SheetLine>.Failure(phone.Error);
        var email = ProfileText.Email(row.Email);
        if (!email.IsSuccess) return Result<SheetLine>.Failure(email.Error);
        if (email.Value.Value is { Length: > MaximumEmailLength }) return Result<SheetLine>.Failure(ImportLineErrors.InvalidEmail);
        var name = SheetText.IsBlank(row.Name) ? null : ProfileText.PersonName(row.Name!);
        if (name is { Length: > DisplayName.MaximumLength }) return Result<SheetLine>.Failure(ImportLineErrors.NameTooLong);
        return Result<SheetLine>.Success(new SheetLine(registration.Value.Value, phone.Value.Value, email.Value.Value, name));
    }
}
