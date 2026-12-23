using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Tracks;

/// <summary>The refusals of the rules of a video in a day.</summary>
public static class LearningLessonErrors
{
    public static DomainError IdRequired { get; } = new("learning.lesson.id_required", "O identificador do vídeo é obrigatório.");

    public static DomainError TitleRequired { get; } = new("learning.lesson.title_required", "O título do vídeo é obrigatório.");

    public static DomainError TitleTooLong { get; } =
        new("learning.lesson.title_too_long", "O título do vídeo excede o limite permitido.");

    public static DomainError DescriptionTooLong { get; } =
        new("learning.lesson.description_too_long", "A descrição do vídeo excede o limite permitido.");

    public static DomainError ProviderReferenceInvalid { get; } =
        new("learning.lesson.provider_reference_invalid", "A referência de mídia do provedor é obrigatória e deve ser válida.");

    public static DomainError DurationInvalid { get; } =
        new("learning.lesson.duration_invalid", "A duração do vídeo deve ser positiva.");

    public static DomainError PositionInvalid { get; } =
        new("learning.lesson.position_invalid", "A posição do vídeo deve ser positiva.");
}
