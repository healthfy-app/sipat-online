namespace SipatOnline.DevelopmentData.Demo;

/// <summary>A day of a training: the subject of its course, its slogan and its date. A part without a date is a module.</summary>
public sealed record DemoDay(string Subject, int Position, string Slogan, DateOnly? Date);
