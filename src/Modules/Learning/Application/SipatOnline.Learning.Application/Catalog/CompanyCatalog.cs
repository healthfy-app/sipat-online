namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What the company's plan lets it use: the assuntos, the library's videos and the games.</summary>
public sealed record CompanyCatalog(IReadOnlyList<PlatformCourse> Themes, IReadOnlyList<PlatformLibraryVideo> Videos, IReadOnlyList<LibraryGameModule> Games);
