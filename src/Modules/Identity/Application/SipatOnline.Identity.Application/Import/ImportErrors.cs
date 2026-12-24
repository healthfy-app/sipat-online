using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>Why a whole sheet is refused. Why one line is refused is in <see cref="ImportLineErrors"/>.</summary>
public static class ImportErrors
{
    public static DomainError TooManyRows { get; } =
        new("import.too_many_rows", $"A carga aceita no máximo {ImportParticipants.MaximumRows} linhas.");

    public static DomainError UnitNotListed { get; } = new("import.unit.invalid", "A unidade não está na lista da empresa.");

    public static DomainError NotYourUnit { get; } = new("import.unit.not_yours", "Escolha uma das suas unidades.");

    /// <summary>Not a problem of any line (someone saved the same login at the same time): nothing of the sheet stays.</summary>
    public static DomainError Failed { get; } = new("import.failed", "Não foi possível gravar a carga. Nada foi alterado; tente de novo.");
}
