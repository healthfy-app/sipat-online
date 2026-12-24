using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>The company edits the pictures of its certificates: a cover across the top, an emblem and a picture in the footer.</summary>
public static class CertificateTemplateEndpoints
{
    private static readonly string[] Slots = ["cover", "emblem", "footer"];

    public static IEndpointRouteBuilder MapCertificateTemplateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenant/certificate-template").RequireAuthorization("ManageCompany");

        group.MapGet("", async (ITenantContext tenant, IUseCase<CertificateTemplateQuery, CertificateTemplateView> get, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId) return Results.Forbid();
            return Results.Ok(Response((await get.HandleAsync(new CertificateTemplateQuery(companyId.Value), token)).Value));
        });

        // the logo the operation set for the company's certificates, so the preview shows it where the PDF does
        group.MapGet("/logo", async (ITenantContext tenant, IUseCase<CertificateLogoQuery, byte[]> logo, HttpContext context, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId) return Results.Forbid();
            return (await logo.HandleAsync(new CertificateLogoQuery(companyId.Value), token)).ToHttp(data =>
            {
                context.Response.Headers.CacheControl = "no-cache";
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return Results.File(data, "image/png");
            });
        });

        group.MapGet("/{templateId:guid}/{slot}", async (Guid templateId, string slot, ITenantContext tenant,
            IUseCase<CertificatePictureQuery, CertificateLogo> picture, HttpContext context, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId) return Results.Forbid();
            return (await picture.HandleAsync(new CertificatePictureQuery(companyId.Value, templateId, slot), token)).ToHttp(found =>
            {
                // a template row never changes, so its pictures can be kept by the browser
                context.Response.Headers.CacheControl = VersionedFile.KeptForGood;
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return Results.File(found.Data, found.ContentType);
            });
        });

        // the certificate as it will be issued, with a made-up participant
        group.MapGet("/preview", async (ITenantContext tenant, IUseCase<CertificatePreviewQuery, byte[]> preview, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId) return Results.Forbid();
            return Results.File((await preview.HandleAsync(new CertificatePreviewQuery(companyId.Value), token)).Value, "application/pdf");
        });

        group.MapPut("", async (CertificateTemplateRequest request, ITenantContext tenant, ICurrentActor actor,
            IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView> save, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId || string.IsNullOrWhiteSpace(actor.UserId)) return Results.Forbid();

            return (await save.HandleAsync(new SaveCertificateTemplateCommand(companyId.Value, actor.UserId,
                new SentPicture(request.CoverBase64, request.RemoveCover),
                new SentPicture(request.EmblemBase64, request.RemoveEmblem),
                new SentPicture(request.FooterBase64, request.RemoveFooter)), token)).ToHttp(saved => Results.Ok(Response(saved)));
        })
        .WithMetadata(new RequestSizeLimitAttribute(2_400_000));
        return endpoints;
    }

    private static CertificateTemplateResponse Response(CertificateTemplateView view)
    {
        var logo = view.LogoSize is { } size ? $"/api/tenant/certificate-template/logo?v={size}" : null;
        var template = view.Template;
        return new(Reference(template, 0, template?.Pictures.Cover), Reference(template, 1, template?.Pictures.Emblem),
            Reference(template, 2, template?.Pictures.Footer), logo);
    }

    private static string? Reference(StoredCertificateTemplate? template, int slot, CertificateLogo? picture) =>
        template is null || picture is null ? null : $"/api/tenant/certificate-template/{template.Id:D}/{Slots[slot]}";
}
