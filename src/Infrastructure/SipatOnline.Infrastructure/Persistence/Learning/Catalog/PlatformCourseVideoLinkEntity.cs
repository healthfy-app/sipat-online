using SipatOnline.Infrastructure.Persistence.Learning.Videos;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseVideoLinkEntity
{
    public Guid CourseId { get; set; }

    public Guid VideoId { get; set; }

    public int Position { get; set; }

    /// <summary>Aula à qual o vídeo pertence; nulo em vínculos antigos (tratados como "Aula 1").</summary>
    public Guid? LessonId { get; set; }

    /// <summary>Título exibido só neste curso; nulo usa o título da biblioteca.</summary>
    public string? TitleOverride { get; set; }

    public PlatformCourseEntity Course { get; set; } = null!;

    public PlatformCourseVideoEntity Video { get; set; } = null!;
}
