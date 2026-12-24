using SipatOnline.Learning.Application.Catalog.Offered;
using SipatOnline.Learning.Endpoints.Categories;
using SipatOnline.Learning.Endpoints.Games;
using SipatOnline.Learning.Endpoints.Subjects;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>What a company can make its trainings of, and how it is sorted.</summary>
public sealed record SipatCatalogResponse(
    IReadOnlyList<PlatformCourseResponse> Courses,
    IReadOnlyList<PlatformLibraryVideoResponse> Videos,
    IReadOnlyList<GameModuleResponse> Games,
    IReadOnlyList<CourseCategoryResponse>? Categories = null,
    IReadOnlyList<VideoSubjectResponse>? Subjects = null,
    IReadOnlyList<VideoSubjectsResponse>? VideoSubjects = null)
{
    public static SipatCatalogResponse From(CompanyCatalog catalog) => new(
        catalog.Themes.Select(PlatformCourseResponse.ForCompany).ToArray(),
        catalog.Videos.Select(PlatformLibraryVideoResponse.From).ToArray(),
        catalog.Games.Select(GameModuleResponse.From).ToArray(),
        // how many trainings each has is the operation's to know
        catalog.Labels.Categories.Select(category => new CourseCategoryResponse(category.Id, category.Name, 0)).ToArray(),
        catalog.Labels.Subjects.Select(VideoSubjectResponse.From).ToArray(),
        catalog.Labels.VideoSubjects.Select(VideoSubjectsResponse.From).ToArray());
}
