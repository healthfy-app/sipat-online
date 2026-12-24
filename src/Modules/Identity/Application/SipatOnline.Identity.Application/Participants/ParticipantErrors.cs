using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>Every refusal about the participants' records: the form of one person and the placement of many.</summary>
public static class ParticipantErrors
{
    public static DomainError NotYourUnit { get; } = new("profile.unit.not_yours", "Escolha uma das suas unidades.");
    public static DomainError UnitNotListed { get; } = new("profile.unit.invalid", "A unidade não está na lista da empresa.");
    public static DomainError SectorNotListed { get; } = new("profile.sector.invalid", "O setor não está na lista da empresa.");
    public static DomainError TooManyPeople { get; } =
        new("placement.too_many", $"Escolha no máximo {ChangeParticipantsPlacement.MaximumPeople} pessoas por vez.");
    public static DomainError FieldRequired { get; } = new("placement.field.invalid", "Escolha unidade ou setor.");

    /// <summary>Whoever corrects the record of an administrator does not take their account by the e-mail a new password is sent to.</summary>
    public static DomainError AdministratorEmail { get; } = new(
        "profile.email.administrator", "Só a SIPAT Online ou a própria pessoa muda o e-mail de um administrador.", ErrorKind.Forbidden);

    /// <summary>A registration number someone else of the company has. A coordinator reads only that it is in use.</summary>
    public static DomainError RegistrationTaken(CompanyReach reach) => new(
        "profile.registration.duplicate",
        reach.WholeCompany
            ? "A matrícula pertence a outro colaborador."
            : "Essa matrícula já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.",
        ErrorKind.Conflict);
}
