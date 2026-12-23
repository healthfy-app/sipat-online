namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Aula de um curso, com os vídeos na ordem de exibição.</summary>
public sealed record PlatformCourseLesson(Guid Id, string Title, string? Description, IReadOnlyList<Guid> VideoIds);
