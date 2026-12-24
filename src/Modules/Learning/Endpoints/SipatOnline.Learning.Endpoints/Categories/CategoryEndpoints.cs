using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Categories;

namespace SipatOnline.Learning.Endpoints.Categories;

/// <summary>The subject areas of the library (Alimentação, Postura...) and the one a training is in, kept by the operation.</summary>
public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Course categories")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/categories", async (
            IUseCase<ListCourseCategoriesQuery, IReadOnlyList<CountedCategory>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListCourseCategoriesQuery(), cancellationToken))
                .ToHttp(categories => TypedResults.Ok(categories.Select(item => CourseCategoryResponse.From(item.Category, item.CourseCount)).ToArray())))
            .WithName("ListCourseCategories");

        catalog.MapPost("/categories", async (
            CategoryRequest request, IUseCase<CreateCourseCategoryCommand, KeptCategory> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateCourseCategoryCommand(request.Name), cancellationToken)).ToHttp(Kept))
            .WithName("CreateCourseCategory");

        catalog.MapPut("/categories/{id:guid}", async (
            Guid id, CategoryRequest request, IUseCase<RenameCourseCategoryCommand, Done> rename, CancellationToken cancellationToken) =>
            (await rename.HandleAsync(new RenameCourseCategoryCommand(id, request.Name), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("RenameCourseCategory");

        catalog.MapDelete("/categories/{id:guid}", async (Guid id, IUseCase<DeleteCourseCategoryCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteCourseCategoryCommand(id), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("DeleteCourseCategory");

        catalog.MapPut("/courses/{courseId:guid}/category", async (
            Guid courseId, SetCategoryRequest request, IUseCase<SetCourseCategoryCommand, Done> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetCourseCategoryCommand(courseId, request.CategoryId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("SetCourseCategory");

        return endpoints;
    }

    private static Results<Created<CourseCategoryResponse>, Ok<CourseCategoryResponse>> Kept(KeptCategory kept)
    {
        var category = CourseCategoryResponse.From(kept.Category);
        return kept.IsNew ? TypedResults.Created($"/api/platform/catalog/categories/{category.Id:D}", category) : TypedResults.Ok(category);
    }
}
