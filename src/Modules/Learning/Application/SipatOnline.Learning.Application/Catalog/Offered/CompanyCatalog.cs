using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog.Offered;

/// <summary>What the company's plan lets it use: the assuntos, the library's videos and the games, and how they are sorted.</summary>
public sealed record CompanyCatalog(
    IReadOnlyList<PlatformCourse> Themes,
    IReadOnlyList<PlatformLibraryVideo> Videos,
    IReadOnlyList<LibraryGameModule> Games,
    CatalogLabels Labels);
