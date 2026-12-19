using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>The refusals of the window of a company's trainings.</summary>
public static class TrainingWindowErrors
{
    public const string EndedCode = "sipat.training_ended";

    public const string AfterAccessCode = "sipat.training_after_access";

    public static DomainError Ended { get; } =
        new(EndedCode, "Este treinamento já terminou e não pode mais ser alterado. Para fazer outro igual, use \"Duplicar\".", ErrorKind.Forbidden);

    public static DomainError AfterAccess(DateOnly until) =>
        new(AfterAccessCode,
            $"O treinamento precisa terminar até {until.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}, o último dia da SIPAT da empresa.",
            ErrorKind.Conflict);
}
