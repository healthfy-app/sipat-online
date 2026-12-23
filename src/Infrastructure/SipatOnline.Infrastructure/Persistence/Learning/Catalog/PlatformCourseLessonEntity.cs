namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

/// <summary>Aula de um curso: agrupa vídeos na ordem em que o participante os verá.</summary>
public sealed class PlatformCourseLessonEntity
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Position { get; set; }

    /// <summary>The day this Título is delivered on, in a company's training; null when it has no date (a "Módulo").</summary>
    public DateOnly? Date { get; set; }

    /// <summary>The assunto chosen for the day, when there is one.</summary>
    public string? Subject { get; set; }

    public PlatformCourseEntity Course { get; set; } = null!;
}
