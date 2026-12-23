using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Tracks;

/// <summary>The refusals of a revision's own rules: what is published does not change.</summary>
public static class LearningTrackRevisionErrors
{
    private const string ImmutableCode = "learning.revision.immutable";

    public static DomainError IdRequired { get; } = new("learning.revision.id_required", "O identificador da revisão é obrigatório.");

    public static DomainError OwnerRequired { get; } =
        new("learning.revision.owner_required", "O conteúdo e a empresa da revisão são obrigatórios.");

    public static DomainError NumberInvalid { get; } = new("learning.revision.number_invalid", "O número da revisão deve ser positivo.");

    public static DomainError CreatedAtRequired { get; } = new("learning.created_at.required", "A data de criação é obrigatória.");

    public static DomainError PublishedAtRequired { get; } = new("learning.published_at.required", "A data de publicação é obrigatória.");

    public static DomainError LessonsInvalid { get; } = new("learning.revision.lessons_invalid", "A revisão contém itens inválidos.");

    public static DomainError LessonLimit { get; } = new("learning.revision.lesson_limit", "A revisão atingiu o limite de itens.");

    public static DomainError Empty { get; } =
        new("learning.revision.empty", "Adicione ao menos um vídeo antes de publicar o conteúdo.");

    public static DomainError NotPublished { get; } =
        new("learning.revision.not_published", "Somente uma revisão publicada pode originar uma nova revisão.");

    public static DomainError Immutable { get; } =
        new(ImmutableCode, "Uma revisão publicada não pode ser alterada.", ErrorKind.Conflict);

    public static DomainError AlreadyPublished { get; } = new(ImmutableCode, "A revisão já foi publicada.", ErrorKind.Conflict);
}
