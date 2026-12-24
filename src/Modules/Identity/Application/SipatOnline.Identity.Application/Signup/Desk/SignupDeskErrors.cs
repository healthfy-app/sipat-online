using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the desk of the signup is told when it cannot do what it was asked.</summary>
public static class SignupDeskErrors
{
    public const int MaximumDecisions = 100;

    /// <summary>Why someone stays waiting while the others are let in.</summary>
    public static DomainError RegistrationLeftOut { get; } =
        new("signup.registration.left_out", "A matrícula já é de outro colaborador. Corrija antes de liberar.", ErrorKind.Conflict);

    public static DomainError TooManyIds { get; } = new("signup.too_many_ids", $"Escolha de 1 a {MaximumDecisions} pessoas por vez.");
    public static DomainError Conflict { get; } =
        new("signup.conflict", "Alguém cadastrou uma dessas pessoas agora mesmo. Atualize a lista e tente de novo.", ErrorKind.Conflict);
    public static DomainError Decided { get; } = new("signup.request.not_found", "Esse pedido já foi decidido.", ErrorKind.NotFound);
    public static DomainError Name { get; } = Invalid("name", "Escreva o nome completo, só com letras.");
    public static DomainError NotYourUnit { get; } = Invalid("unit", "Escolha uma unidade que você coordena.");
    public static DomainError UnknownUnit { get; } = Invalid("unit", "A unidade não está na lista da empresa.");
    public static DomainError UnknownSector { get; } = Invalid("sector", "O setor não está na lista da empresa.");
    public static DomainError SectorNotOfUnit { get; } = Invalid("sector", "O setor não é desta unidade.");
    public static DomainError RegistrationTaken { get; } = Invalid("registration", "Essa matrícula já é de outra pessoa.");

    public static DomainError Invalid(string field, string message) => new($"signup.{field}.invalid", message);

    /// <summary>The people chosen, each once: from 1 to <see cref="MaximumDecisions"/>.</summary>
    public static Result<Guid[]> Chosen(IReadOnlyList<Guid>? ids)
    {
        var distinct = (ids ?? []).Distinct().ToArray();
        return distinct.Length is 0 or > MaximumDecisions ? Result<Guid[]>.Failure(TooManyIds) : Result<Guid[]>.Success(distinct);
    }
}
