using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Sipats;

/// <summary>Every refusal of a training's own rules: its code, its message and the kind of answer it gets.</summary>
public static class SipatEventErrors
{
    public static DomainError IdRequired { get; } = new("sipat.id.required", "O identificador interno do treinamento é obrigatório.");

    public static DomainError CompanyRequired { get; } = new("sipat.tenant.required", "A empresa do treinamento é obrigatória.");

    public static DomainError TitleRequired { get; } = new("sipat.title.required", "O título do treinamento é obrigatório.");

    public static DomainError TitleTooLong { get; } =
        new("sipat.title.too_long", $"O título do treinamento não pode exceder {SipatEventTitle.MaximumLength} caracteres.");

    public static DomainError DescriptionTooLong { get; } = new(
        "sipat.description.too_long",
        $"A descrição do treinamento não pode exceder {SipatEvent.MaximumDescriptionLength} caracteres.");

    public static DomainError ScheduleRequired { get; } =
        new("sipat.schedule.required", "As datas de início e fim do treinamento são obrigatórias.");

    public static DomainError ScheduleInvalid { get; } = new("sipat.schedule.invalid", "O fim do treinamento deve ser posterior ao início.");

    public static DomainError CreatedAtRequired { get; } =
        new("sipat.created_at.required", "A data de criação do treinamento é obrigatória.");

    public static DomainError StatusInvalid { get; } = new("sipat.status.invalid", "O estado armazenado do treinamento é inválido.");

    public static DomainError PublishInvalidState { get; } =
        new("sipat.publish.invalid_state", "Somente um treinamento em rascunho pode ser publicado.", ErrorKind.Conflict);

    public static DomainError AlreadyCancelled { get; } = new("sipat.cancelled", "O treinamento já está cancelado.", ErrorKind.Conflict);

    public static DomainError ReactivateInvalidState { get; } =
        new("sipat.reactivate.invalid_state", "Somente um treinamento cancelado pode ser reativado.", ErrorKind.Conflict);
}
