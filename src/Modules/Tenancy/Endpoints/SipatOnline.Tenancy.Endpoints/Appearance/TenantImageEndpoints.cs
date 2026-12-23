using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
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
        {
            var logo = await getLogo.HandleAsync(new GetCompanyLogoQuery(key), token);
            if (!logo.IsSuccess) return Results.NotFound();
            // the version is the hash of the picture: a new logo comes with a new address
            context.Response.Headers.CacheControl = string.IsNullOrEmpty(v) ? "no-cache" : "private, max-age=31536000, immutable";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return new LightPicture(logo.Value.Data, logo.Value.ContentType, TenantImageLimits.LogoWidth);
        }).AllowAnonymous().WhenCompanyCloses(StillAnswers.Everyone);

        endpoints.MapGet("/api/tenant/banner/{key}", async (
            string key, IUseCase<GetCompanyBannerQuery, CompanyImage> getBanner, HttpContext context, CancellationToken token) =>
        {
            var banner = await getBanner.HandleAsync(new GetCompanyBannerQuery(key), token);
            if (!banner.IsSuccess) return Results.NotFound();
            context.Response.Headers.CacheControl = "private, max-age=86400, stale-while-revalidate=2592000";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return new LightPicture(banner.Value.Data, banner.Value.ContentType, TenantImageLimits.BannerWidth);
        }).AllowAnonymous().WhenCompanyCloses(StillAnswers.Everyone);

        return endpoints;
    }
}
