using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The refusals of the catalog's trainings: what they are, what they hold and their picture.</summary>
public static class CatalogErrors
{
    public static DomainError Forbidden { get; } =
        new("learning.platform_course.forbidden", "Somente a operação pode gerenciar o catálogo de treinamentos.", ErrorKind.Forbidden);

    public static DomainError ActorRequired { get; } =
        new("learning.platform_course.actor_required", "Não foi possível identificar o operador da plataforma.");

    public static DomainError CourseNotFound { get; } =
        new("learning.platform_course.not_found", "O treinamento não foi encontrado.", ErrorKind.NotFound);

    public static DomainError TitleInvalid { get; } =
        new("learning.platform_course.title_invalid", "O título do treinamento deve ter entre 1 e 200 caracteres.");

    public static DomainError DescriptionInvalid { get; } =
        new("learning.platform_course.description_invalid", "A descrição deve ter no máximo 2.000 caracteres.");

    public static DomainError StatusInvalid { get; } =
        new("learning.platform_course.status_invalid", "O status do treinamento é inválido.");

    /// <summary>It cannot be published while it has no video.</summary>
    public static DomainError PublishRequiresVideo { get; } =
        new("learning.platform_course.publish_requires_video", "Vincule ao menos um vídeo antes de publicar o treinamento.");

    /// <summary>One already published cannot be left without videos.</summary>
    public static DomainError PublishedRequiresVideo { get; } =
        new("learning.platform_course.publish_requires_video", "Um treinamento publicado precisa ter ao menos um vídeo.");

    public static DomainError VideosRepeated { get; } =
        new("learning.platform_course.videos_invalid", "Informe cada vídeo no máximo uma vez.");

    public static DomainError ListedVideoNotFound { get; } =
        new("learning.platform_course.video_not_found", "Um dos vídeos informados não foi encontrado.", ErrorKind.NotFound);

    public static DomainError LessonsInvalid { get; } =
        new("learning.platform_course.lessons_invalid", "Informe de 0 a 100 aulas.");

    public static DomainError LessonInvalid { get; } =
        new("learning.platform_course.lesson_invalid", "Cada aula precisa de um título de até 200 caracteres.");

    public static DomainError LessonVideoTitleInvalid { get; } =
        new("learning.platform_course.video_title_invalid", "O título do vídeo pode ter até 200 caracteres.");

    public static DomainError CoverMissing { get; } =
        new("learning.platform_course.cover_missing", "Selecione uma foto para o treinamento.");

    public static DomainError CoverSizeInvalid { get; } =
        new("learning.platform_course.cover_size_invalid", "A foto deve ter entre 1 byte e 2 MB.");

    public static DomainError CoverContentInvalid { get; } =
        new("learning.platform_course.cover_content_invalid", "Envie um arquivo PNG, JPEG ou WebP com formato compatível.");

    public static DomainError CoverNotFound { get; } =
        new("learning.platform_course.cover_not_found", "O treinamento não tem foto.", ErrorKind.NotFound);

    /// <summary>A company's training is its content: it leaves only with the training, from the company's own list.</summary>
    public static DomainError OfACompany { get; } =
        new("learning.platform_course.company_training",
            "Este treinamento é de uma empresa. Cancele-o na tela de treinamentos da empresa.", ErrorKind.Conflict);

    public static DomainError OnlyAModelIsOffered { get; } =
        new("learning.platform_course.company_training", "Só um modelo do Conteúdo pode ser oferecido como SIPAT pronta.", ErrorKind.Conflict);

    public static DomainError VideoNotReady(string video) =>
        new("learning.platform_course.video_not_ready", $"O vídeo \"{video}\" ainda não está pronto e não pode entrar num treinamento.");
}
