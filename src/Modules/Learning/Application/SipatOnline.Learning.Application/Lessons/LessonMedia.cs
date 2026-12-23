namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The catalog video behind a lesson, and which of its 480p and 1080p versions exist.</summary>
public sealed record LessonMedia(Guid VideoId, string ContentType, bool HasSd480, bool HasFhd1080 = false);
