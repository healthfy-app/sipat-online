using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>The company edits the pictures of its certificates: a cover across the top, an emblem and a picture in the footer.</summary>
public static class CertificateTemplateEndpoints
{
    private static readonly string[] Slots = ["cover", "emblem", "footer"];

    public static IEndpointRouteBuilder MapCertificateTemplateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenant/certificate-template").WithTags("Certificates").RequireAuthorization("ManageCompany");

        group.MapGet("", async (IUseCase<CertificateTemplateQuery, CertificateTemplateView> get, CancellationToken token) =>
            (await get.HandleAsync(new CertificateTemplateQuery(), token)).ToHttp(view => TypedResults.Ok(Response(view))));

        // the logo the operation set for the company's certificates, so the preview shows it where the PDF does
        group.MapGet("/logo", async (IUseCase<CertificateLogoQuery, byte[]> logo, HttpContext context, CancellationToken token) =>
            (await logo.HandleAsync(new CertificateLogoQuery(), token)).ToHttp(data =>
            {
                context.Response.Headers.CacheControl = "no-cache";
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return TypedResults.File(data, "image/png");
            }))
            .HandsOver("image/png");

        group.MapGet("/{templateId:guid}/{slot}", async (
            Guid templateId, string slot, IUseCase<CertificatePictureQuery, CertificateLogo> picture, HttpContext context, CancellationToken token) =>
            (await picture.HandleAsync(new CertificatePictureQuery(templateId, slot), token)).ToHttp(found =>
            {
                // a template row never changes, so its pictures can be kept by the browser
                context.Response.Headers.CacheControl = VersionedFile.KeptForGood;
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return TypedResults.File(found.Data, found.ContentType);
            }))
            .HandsOver("image/png", "image/jpeg");

        // the certificate as it will be issued, with a made-up participant
        group.MapGet("/preview", async (IUseCase<CertificatePreviewQuery, byte[]> preview, CancellationToken token) =>
            (await preview.HandleAsync(new CertificatePreviewQuery(), token)).ToHttp(pdf => TypedResults.File(pdf, "application/pdf")))
            .HandsOver("application/pdf");

        group.MapPut("", async (CertificateTemplateRequest request, IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView> save, CancellationToken token) =>
            (await save.HandleAsync(new SaveCertificateTemplateCommand(
                new SentPicture(request.CoverBase64, request.RemoveCover),
                new SentPicture(request.EmblemBase64, request.RemoveEmblem),
                new SentPicture(request.FooterBase64, request.RemoveFooter)), token)).ToHttp(saved => TypedResults.Ok(Response(saved))))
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
