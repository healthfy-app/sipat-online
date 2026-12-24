namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The dubbed sound of a lesson's video in one language.</summary>
public sealed record LessonAudioQuery(Guid LessonId, string Language, bool ThroughServer);
