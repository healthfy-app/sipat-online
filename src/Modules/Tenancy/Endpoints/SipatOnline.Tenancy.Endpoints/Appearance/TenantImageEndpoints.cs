using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Endpoints.Appearance;

/// <summary>The company's logo and entry banner as pictures for the page: on a company's address, only its own.</summary>
public static class TenantImageEndpoints
{
    public static IEndpointRouteBuilder MapTenantImageEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/tenant/logo/{key}", async (
                string key, string? v, IUseCase<GetCompanyLogoQuery, CompanyImage> getLogo, HttpContext context, CancellationToken token) =>
                Picture(await getLogo.HandleAsync(new GetCompanyLogoQuery(key), token), v, TenantImageLimits.LogoWidth, context))
            .WithTags("Tenant")
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone);

        endpoints.MapGet("/api/tenant/banner/{key}", async (
                string key, string? v, IUseCase<GetCompanyBannerQuery, CompanyImage> getBanner, HttpContext context, CancellationToken token) =>
                Picture(await getBanner.HandleAsync(new GetCompanyBannerQuery(key), token), v, TenantImageLimits.BannerWidth, context))
            .WithTags("Tenant")
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone);

        return endpoints;
    }

    /// <summary>The version is the hash of the picture, so an address that carries one never shows another picture.</summary>
    private static Results<LightPicture, ProblemHttpResult> Picture(Result<CompanyImage> found, string? version, int width, HttpContext context) => found.ToHttp(image =>
    {
        context.Response.Headers.CacheControl = string.IsNullOrEmpty(version) ? "no-cache" : "private, max-age=31536000, immutable";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return new LightPicture(image.Data, image.ContentType, width);
    });
}
