using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>The participant's certificates: the list, asking for one, and its PDF.</summary>
public static class CertificateEndpoints
{
    public static IEndpointRouteBuilder MapCertificateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var learning = endpoints.MapGroup("/api/learning")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities");

        learning.MapGet("/certificates", async (
                IUseCase<CertificatesQuery, IReadOnlyList<CertificateEligibility>> listCertificates, CancellationToken cancellationToken) =>
            (await listCertificates.HandleAsync(new CertificatesQuery(), cancellationToken))
                .ToHttp(trainings => Results.Ok(trainings.Select(CertificateEligibilityResponse.From))));

        learning.MapPost("/sipats/{sipatId:guid}/certificate", async (
                Guid sipatId, IUseCase<IssueCertificateCommand, ParticipationCertificate> issueCertificate, CancellationToken cancellationToken) =>
            (await issueCertificate.HandleAsync(new IssueCertificateCommand(sipatId), cancellationToken))
                .ToHttp(certificate => Results.Ok(CertificateResponse.From(certificate))));

        // whoever is signed in: the person themselves, and who administrates them (the use case tells them apart)
        endpoints.MapGet("/api/learning/certificates/{certificateId:guid}/pdf", async (
                Guid certificateId,
                bool? inline,
                HttpContext context,
                IUseCase<CertificatePdfQuery, CertificatePdf> openCertificate,
                CancellationToken cancellationToken) =>
            (await openCertificate.HandleAsync(new CertificatePdfQuery(certificateId), cancellationToken)).Answer(context, inline))
            .RequireAuthorization();

        return endpoints;
    }
}
