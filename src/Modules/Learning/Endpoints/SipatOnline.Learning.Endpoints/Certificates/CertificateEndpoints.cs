using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>The participant's certificates: the list, asking for one, and its PDF.</summary>
public static class CertificateEndpoints
{
    public static IEndpointRouteBuilder MapCertificateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var learning = endpoints.MapGroup("/api/learning")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities");

        // the proof of the SIPAT they took is theirs for good, so a closed company still gives it
        learning.MapGet("/certificates", async (
                IUseCase<CertificatesQuery, IReadOnlyList<CertificateEligibility>> listCertificates, CancellationToken cancellationToken) =>
            (await listCertificates.HandleAsync(new CertificatesQuery(), cancellationToken))
                .ToHttp(trainings => TypedResults.Ok(trainings.Select(CertificateEligibilityResponse.From))))
            .WhenCompanyCloses(StillAnswers.Everyone);

        learning.MapPost("/sipats/{sipatId:guid}/certificate", async (
                Guid sipatId, IUseCase<IssueCertificateCommand, ParticipationCertificate> issueCertificate, CancellationToken cancellationToken) =>
            (await issueCertificate.HandleAsync(new IssueCertificateCommand(sipatId), cancellationToken))
                .ToHttp(certificate => TypedResults.Ok(CertificateResponse.From(certificate))))
            .WhenCompanyCloses(StillAnswers.Collaborators);

        // whoever is signed in: the person themselves, and who administrates them (the use case tells them apart)
        endpoints.MapGet("/api/learning/certificates/{certificateId:guid}/pdf", async (
                Guid certificateId,
                bool? inline,
                HttpContext context,
                IUseCase<CertificatePdfQuery, CertificatePdf> openCertificate,
                CancellationToken cancellationToken) =>
            (await openCertificate.HandleAsync(new CertificatePdfQuery(certificateId), cancellationToken)).Answer(context, inline))
            .HandsOver("application/pdf")
            .WithTags("Certificates")
            .RequireAuthorization()
            .WhenCompanyCloses(StillAnswers.Everyone);

        return endpoints;
    }
}
