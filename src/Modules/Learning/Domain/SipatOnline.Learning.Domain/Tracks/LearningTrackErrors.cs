using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Tracks;

/// <summary>The refusals of a day's own rules.</summary>
public static class LearningTrackErrors
{
    public static DomainError IdRequired { get; } = new("learning.track.id_required", "O identificador do conteúdo é obrigatório.");

    public static DomainError CompanyRequired { get; } = new("learning.tenant.required", "A empresa do conteúdo é obrigatória.");

    public static DomainError TrainingRequired { get; } = new("learning.sipat.required", "O treinamento do conteúdo é obrigatório.");

    public static DomainError TitleRequired { get; } = new("learning.track.title_required", "O título do conteúdo é obrigatório.");

    public static DomainError TitleTooLong { get; } =
        new("learning.track.title_too_long", "O título do conteúdo excede o limite permitido.");

    public static DomainError DescriptionTooLong { get; } =
        new("learning.track.description_too_long", "A descrição do conteúdo excede o limite permitido.");

    public static DomainError CreatedAtRequired { get; } = new("learning.created_at.required", "A data de criação é obrigatória.");

    public static DomainError RevisionOfAnother { get; } =
        new("learning.revision.invalid", "A revisão publicada não pertence a este conteúdo.");
}
