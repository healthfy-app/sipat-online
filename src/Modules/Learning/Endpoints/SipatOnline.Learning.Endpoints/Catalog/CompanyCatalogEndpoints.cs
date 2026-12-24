using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Catalog.Offered;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>The catalog as the company's administrator sees it: what a day of a SIPAT can be made of, read only.</summary>
public static class CompanyCatalogEndpoints
{
    public static IEndpointRouteBuilder MapCompanyCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/admin/sipat-catalog")
            .WithTags("SIPAT catalog")
            .RequireAuthorization("ManageUnits");

        catalog.MapGet("/", async (IUseCase<CompanyCatalogQuery, CompanyCatalog> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CompanyCatalogQuery(), cancellationToken)).ToHttp(offered => TypedResults.Ok(SipatCatalogResponse.From(offered))))
            .WithName("GetSipatCatalog");

        catalog.MapGet("/courses/{courseId:guid}/cover", async (
            Guid courseId, string? v, HttpContext context, IUseCase<CompanyCatalogCoverQuery, PlatformCourseCover> get,
            CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CompanyCatalogCoverQuery(courseId), cancellationToken))
                .ToHttp(cover => VersionedPicture.File(context, v, cover.Data, cover.ContentType)))
            .WithName("GetSipatCatalogCover");

        return endpoints;
    }
}
