using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>What the lists of the company say when they cannot do what was asked.</summary>
public static class RegistryErrors
{
    public const int MaximumNameLength = 100;

    public static DomainError CompanyRequired => IdentityErrors.CompanyRequired;
    public static DomainError CannotRead { get; } = new("identity.forbidden", "Você não tem permissão para consultar as listas da empresa.", ErrorKind.Forbidden);
    public static DomainError CannotChange { get; } = new("identity.forbidden", "Você não tem permissão para alterar as listas da empresa.", ErrorKind.Forbidden);
    public static DomainError AdministratorOnly { get; } = new("identity.forbidden", "Só o administrador altera as listas da empresa.", ErrorKind.Forbidden);
    public static DomainError NotFound { get; } = new("registry.not_found", "O item não foi encontrado.", ErrorKind.NotFound);
    public static DomainError Duplicate { get; } = new("registry.name.duplicate", "Já existe um item com esse nome.", ErrorKind.Conflict);
    public static DomainError NameInvalid { get; } = new("registry.name.invalid", $"O nome deve ter até {MaximumNameLength} caracteres.");

    public static DomainError SectorInactive(string name) =>
        new("registry.sector.inactive", $"O setor {name} está desativado na empresa. Peça ao administrador para reativar.");

    public static DomainError UnitSectorInUse(int people) => new("registry.unit_sector.in_use",
        people == 1 ? "1 pessoa desta unidade está neste setor. Mude o setor dela antes." : $"{people} pessoas desta unidade estão neste setor. Mude o setor delas antes.",
        ErrorKind.Conflict);

    /// <summary>A name as the lists keep it: the spaces of each side out, and one between each word.</summary>
    public static string Normalize(string? value) => string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
