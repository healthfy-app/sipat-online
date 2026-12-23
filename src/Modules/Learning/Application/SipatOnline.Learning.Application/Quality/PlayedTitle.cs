namespace SipatOnline.Learning.Application.Quality;

/// <summary>What a played video is called. One that is no longer in the library goes by the name of its place in the training.</summary>
public sealed record PlayedTitle(string Title, bool InLibrary);
