namespace SipatOnline.DevelopmentData.Demo;

/// <summary>A course of the public page: the option (program) it is in, its title and its lessons.</summary>
public sealed record DemoCourse(int Option, string Title, string[] Lessons);
