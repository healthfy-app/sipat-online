namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A Título ("Aula") of a training and, where the training has days, the day it is.</summary>
/// <param name="Subject">The assunto chosen for the day, when there is one.</param>
public sealed record GridLesson(Guid Id, string Title, string? Description = null, DateOnly? Date = null, string? Subject = null);
