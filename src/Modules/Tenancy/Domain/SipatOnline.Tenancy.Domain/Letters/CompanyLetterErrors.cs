using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Letters;

/// <summary>Why a letter does not go as it was written.</summary>
public static class CompanyLetterErrors
{
    public static DomainError Invalid { get; } = new("letter.invalid", $"Escreva a mensagem, com até {CompanyLetterLengths.Text} letras.", ErrorKind.Validation);

    public static DomainError EmailInvalid { get; } = new("letter.email.invalid", "Confira o e-mail: falta algo nele.", ErrorKind.Validation);

    public static DomainError PhoneInvalid { get; } = new("letter.phone.invalid", "Confira o número do WhatsApp, com o DDD.", ErrorKind.Validation);

    public static DomainError SubjectInvalid { get; } = new("letter.subject.invalid", $"Escreva o assunto, com até {CompanyLetterLengths.Subject} letras.", ErrorKind.Validation);
}
