using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The refusals of choosing who a training is for.</summary>
public static class AudienceErrors
{
    public static DomainError TooManyGroups { get; } =
        new("audience.too_many", $"Marque no máximo {AudienceRules.MaximumTargets} grupos.");

    public static DomainError UnitInvalid { get; } = new("audience.unit.invalid", "A unidade não está na lista da empresa.");

    public static DomainError SectorInvalid { get; } = new("audience.sector.invalid", "O setor não está na lista da empresa.");

    public static DomainError OutOfReach { get; } =
        new("sipat.audience.reach", "Escolha só as unidades que você coordena.", ErrorKind.Forbidden);
}
