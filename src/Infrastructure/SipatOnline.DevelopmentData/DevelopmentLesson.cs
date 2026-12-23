namespace SipatOnline.DevelopmentData;

/// <summary>A lesson of the development data.</summary>
/// <param name="Video">The reference of the sample it plays.</param>
public sealed record DevelopmentLesson(string Title, string? Description, string Video);
