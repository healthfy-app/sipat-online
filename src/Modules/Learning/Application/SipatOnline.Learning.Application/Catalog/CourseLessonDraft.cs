namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Estrutura enviada pelo editor: aulas na ordem, cada uma com seus vídeos.</summary>
public sealed record CourseLessonDraft(Guid? Id, string Title, string? Description, IReadOnlyList<CourseLessonVideoDraft> Videos);
