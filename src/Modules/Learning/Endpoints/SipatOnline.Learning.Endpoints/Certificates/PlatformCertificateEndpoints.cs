using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>What the operation does with a company's certificates: sets their logo, and opens any of them.</summary>
public static class PlatformCertificateEndpoints
{
    public static IEndpointRouteBuilder MapPlatformCertificateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var company = endpoints.MapGroup("/api/platform/companies/{companyId:guid}/learning").WithTags("Certificates").RequireAuthorization("ManagePlatform");

        company.MapGet("/certificate-logo", async (
                Guid companyId, IUseCase<CertificateLogoStatusQuery, CertificateLogoStatus> getStatus, CancellationToken cancellationToken) =>
            (await getStatus.HandleAsync(new CertificateLogoStatusQuery(companyId), cancellationToken)).ToHttp(status => TypedResults.Ok(status)));

        company.MapGet("/certificate-logo/image", async (
                Guid companyId, IUseCase<CompanyCertificateLogoQuery, byte[]> getLogo, CancellationToken cancellationToken) =>
            (await getLogo.HandleAsync(new CompanyCertificateLogoQuery(companyId), cancellationToken))
                .ToHttp(logo => TypedResults.File(logo, "image/png")))
            .HandsOver("image/png");

        company.MapPut("/certificate-logo", async (
                Guid companyId,
                HttpRequest request,
                IUseCase<SetCertificateLogoCommand, CertificateLogoStatus> setLogo,
                CancellationToken cancellationToken) =>
        {
            var sent = await ReadAsync(request, CertificatePictureLimits.MaximumLogoBytes, cancellationToken);
            return (await setLogo.HandleAsync(new SetCertificateLogoCommand(companyId, sent, request.ContentType), cancellationToken))
                .ToHttp(status => TypedResults.Ok(status));
        });

        company.MapGet("/certificates/{certificateId:guid}/pdf", async (
                Guid companyId,
                Guid certificateId,
                bool? inline,
                HttpContext context,
                IUseCase<CompanyCertificatePdfQuery, CertificatePdf> openCertificate,
                CancellationToken cancellationToken) =>
            (await openCertificate.HandleAsync(new CompanyCertificatePdfQuery(companyId, certificateId), cancellationToken))
                .Answer(context, inline))
            .HandsOver("application/pdf");

        return endpoints;
    }

    /// <summary>The file sent as the whole body; null when it is larger than <paramref name="maximumBytes"/>, and then it is not read to the end.</summary>
    private static async Task<byte[]?> ReadAsync(HttpRequest request, int maximumBytes, CancellationToken cancellationToken)
    {
        if (request.ContentLength > maximumBytes) return null;
        var buffer = new byte[maximumBytes + 1];
        var length = await request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        return length > maximumBytes ? null : buffer[..length];
    }
}
