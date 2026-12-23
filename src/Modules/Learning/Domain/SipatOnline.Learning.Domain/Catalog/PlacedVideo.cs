namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A video in its place in a training, in the Título (lesson) that holds it.</summary>
/// <param name="LessonId">Null in the trainings from before the Títulos.</param>
/// <param name="Title">The name it has in this training alone; null keeps the one of the library.</param>
public sealed record PlacedVideo(Guid VideoId, Guid? LessonId, string? Title = null);
