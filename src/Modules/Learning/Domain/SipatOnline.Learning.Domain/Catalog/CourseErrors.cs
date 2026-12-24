using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Why what was typed of a training of the library is not taken.</summary>
public static class CourseErrors
{
    private static readonly string LongestDescription = CourseDescription.MaximumLength.ToString("N0", Portuguese.Culture);

    public static DomainError TitleInvalid { get; } =
        new("learning.platform_course.title_invalid", $"O título do treinamento deve ter entre 1 e {CourseTitle.MaximumLength} caracteres.");

    public static DomainError DescriptionInvalid { get; } =
        new("learning.platform_course.description_invalid", $"A descrição deve ter no máximo {LongestDescription} caracteres.");

    public static DomainError LessonsInvalid { get; } =
        new("learning.platform_course.lessons_invalid", $"O treinamento pode ter até {LessonRules.MaximumLessons} títulos.");

    public static DomainError LessonInvalid { get; } =
        new("learning.platform_course.lesson_invalid", $"Cada título precisa de um nome de até {CourseTitle.MaximumLength} caracteres.");

    public static DomainError LessonVideoTitleInvalid { get; } =
        new("learning.platform_course.video_title_invalid", $"O título do vídeo pode ter até {CourseTitle.MaximumLength} caracteres.");
}
