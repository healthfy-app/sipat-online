using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Progress;

/// <summary>The refusals of the rules of a participant's progress in a video.</summary>
public static class LearningProgressErrors
{
    private const string AccessDateCode = "learning.progress.access_date_invalid";

    public static DomainError IdRequired { get; } = new("learning.progress.id_required", "O identificador do progresso é obrigatório.");

    public static DomainError IdentitiesRequired { get; } =
        new("learning.progress.identities_required", "Os identificadores do progresso são obrigatórios.");

    public static DomainError DurationInvalid { get; } =
        new("learning.progress.duration_invalid", "A duração do vídeo deve ser positiva.");

    public static DomainError ThresholdInvalid { get; } =
        new("learning.progress.threshold_invalid", "O percentual mínimo de conclusão deve estar entre 1 e 100.");

    public static DomainError DateRequired { get; } =
        new("learning.progress.date_required", "A data inicial do progresso é obrigatória.");

    public static DomainError PersistedDataInvalid { get; } =
        new("learning.progress.persisted_data_invalid", "O progresso persistido é inválido.");

    public static DomainError CompletionInvalid { get; } =
        new("learning.progress.completion_invalid", "O estado de conclusão persistido é inválido.");

    public static DomainError PositionInvalid { get; } =
        new("learning.progress.position_invalid", "A posição informada está fora do vídeo.");

    public static DomainError RangeInvalid { get; } =
        new("learning.progress.range_invalid", "O intervalo reproduzido está fora do vídeo.");

    public static DomainError AccessDateInvalid { get; } = new(AccessDateCode, "A data de acesso é inválida.");

    public static DomainError VerificationDateInvalid { get; } = new(AccessDateCode, "A data de verificação é inválida.");
}
