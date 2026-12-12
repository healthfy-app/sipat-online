using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Api.Endpoints;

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
            var data = await logo.HandleAsync(new CertificateLogoQuery(companyId.Value), token);
            if (!data.IsSuccess) return Results.NotFound();
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(data.Value, "image/png");
        });

        group.MapGet("/{templateId:guid}/{slot}", async (Guid templateId, string slot, ITenantContext tenant,
            IUseCase<CertificatePictureQuery, CertificateLogo> picture, HttpContext context, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is null) return Results.Forbid();
            var found = await picture.HandleAsync(new CertificatePictureQuery(templateId, slot), token);
            if (!found.IsSuccess) return Results.NotFound();
            // a template row never changes, so its pictures can be kept by the browser
            context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(found.Value.Data, found.Value.ContentType);
        });

        // the certificate as it will be issued, with a made-up participant
        group.MapGet("/preview", async (ITenantContext tenant, IUseCase<CertificatePreviewQuery, byte[]> preview, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } companyId) return Results.Forbid();
            return Results.File((await preview.HandleAsync(new CertificatePreviewQuery(companyId.Value), token)).Value, "application/pdf");
        });

        group.MapPut("", async (CertificateTemplateRequest request, ITenantContext tenant, ICurrentActor actor, ICompanyPlans plans,
            IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView> save, CancellationToken token) =>
        {
            if (!(await plans.CapabilitiesAsync(token)).CustomCertificate)
                return PlanGate.Refused(PlanFeature.Certificate, $"O certificado personalizado está disponível a partir do plano {PlanFeatures.From(PlanFeature.Certificate)}.", "tenant.certificate.unavailable");
            if (tenant.CurrentTenantId is not { } companyId || string.IsNullOrWhiteSpace(actor.UserId)) return Results.Forbid();

            var result = await save.HandleAsync(new SaveCertificateTemplateCommand(companyId.Value, actor.UserId,
                new SentPicture(request.CoverBase64, request.RemoveCover),
                new SentPicture(request.EmblemBase64, request.RemoveEmblem),
                new SentPicture(request.FooterBase64, request.RemoveFooter)), token);
            return result.IsSuccess ? Results.Ok(Response(result.Value)) : Refused(result.Error);
        })
        .WithMetadata(new RequestSizeLimitAttribute(2_400_000));
        return endpoints;
    }

    /// <summary>The refusals as this route always gave them: the message alone, with its status.</summary>
    private static IResult Refused(DomainError error) => error.Kind switch
    {
        ErrorKind.NotFound => Results.NotFound(),
        ErrorKind.TooLarge => Results.Problem(statusCode: 413, detail: error.Message),
        _ => Results.Problem(statusCode: 400, detail: error.Message),
    };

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

public sealed record CertificateTemplateRequest(
    string? CoverBase64 = null, bool RemoveCover = false,
    string? EmblemBase64 = null, bool RemoveEmblem = false,
    string? FooterBase64 = null, bool RemoveFooter = false);

public sealed record CertificateTemplateResponse(string? CoverReference, string? EmblemReference, string? FooterReference, string? LogoReference);
