namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The picture of a catalog video: the one chosen in the library, or the frame taken when it was converted.</summary>
public sealed record LessonThumbnail(byte[] Data, string ContentType);
