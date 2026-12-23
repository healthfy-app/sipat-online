namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A video in its place in a training, in the Título (lesson) that holds it.</summary>
public sealed record PlacedVideo(Guid VideoId, Guid? LessonId);
