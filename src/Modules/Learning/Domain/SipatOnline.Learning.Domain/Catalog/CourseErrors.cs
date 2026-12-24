using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Why what was typed of a training of the library is not taken.</summary>
public static class CourseErrors
{
    public static DomainError TitleInvalid { get; } =
        new("learning.platform_course.title_invalid", "O título do treinamento deve ter entre 1 e 200 caracteres.");

    public static DomainError DescriptionInvalid { get; } =
        new("learning.platform_course.description_invalid", "A descrição deve ter no máximo 2.000 caracteres.");

    public static DomainError LessonsInvalid { get; } =
        new("learning.platform_course.lessons_invalid", "Informe de 0 a 100 aulas.");

    public static DomainError LessonInvalid { get; } =
        new("learning.platform_course.lesson_invalid", "Cada aula precisa de um título de até 200 caracteres.");

    public static DomainError LessonVideoTitleInvalid { get; } =
        new("learning.platform_course.video_title_invalid", "O título do vídeo pode ter até 200 caracteres.");
}
