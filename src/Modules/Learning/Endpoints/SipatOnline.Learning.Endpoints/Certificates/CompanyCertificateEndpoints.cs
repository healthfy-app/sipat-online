using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>The certificates of a company's people, for who administrates them: the lists, and all the PDFs in one file.</summary>
public static class CompanyCertificateEndpoints
{
    public static IEndpointRouteBuilder MapCompanyCertificateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var company = endpoints.MapGroup("/api/admin/learning").WithTags("Certificates").RequireAuthorization("ManageUnits");

        company.MapGet("/certificates", async (
                Guid? unitId,
                bool? unplaced,
                IUseCase<CompanyCertificatesQuery, IReadOnlyList<CompanyCertificate>> listCertificates,
                CancellationToken cancellationToken) =>
            (await listCertificates.HandleAsync(new CompanyCertificatesQuery(PeopleScope.Asked(unitId, unplaced)), cancellationToken))
                .ToHttp(list => TypedResults.Ok(list)));

        company.MapGet("/certificates/people", async (
                Guid? unitId,
                bool? unplaced,
                Guid? training,
                string? search,
                int? skip,
                string? sort,
                bool? descending,
                IUseCase<CertificatePeopleQuery, CertificatePeople> listPeople,
                CancellationToken cancellationToken) =>
            (await listPeople.HandleAsync(new CertificatePeopleQuery(
                    new CertificateFilter(PeopleScope.Asked(unitId, unplaced), training, search), skip ?? 0, sort, descending), cancellationToken))
                .ToHttp(page => TypedResults.Ok(page)));

        company.MapGet("/certificates/people/{participantId:guid}", async (
                Guid participantId,
                Guid? training,
                IUseCase<PersonCertificatesQuery, IReadOnlyList<PersonCertificate>> listOfPerson,
                CancellationToken cancellationToken) =>
            (await listOfPerson.HandleAsync(new PersonCertificatesQuery(participantId, training), cancellationToken))
                .ToHttp(list => TypedResults.Ok(list)));

        company.MapGet("/certificates/zip", async (
                Guid? unitId,
                bool? unplaced,
                Guid? training,
                string? search,
                IUseCase<CertificatesZipQuery, Stream> download,
                CancellationToken cancellationToken) =>
            (await download.HandleAsync(new CertificatesZipQuery(
                    new CertificateFilter(PeopleScope.Asked(unitId, unplaced), training, search)), cancellationToken))
                .ToHttp(file => TypedResults.File(file, "application/zip", "certificados.zip")))
            .HandsOver("application/zip");

        return endpoints;
    }
}
