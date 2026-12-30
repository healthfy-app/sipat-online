using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The certificates of a company as its administration reads them, only of the people of the scope.</summary>
public interface ICompanyCertificateQueries
{
    /// <summary>Every certificate of the people of the scope, for the overview to put beside each person.</summary>
    Task<IReadOnlyList<CompanyCertificate>> ListAsync(Guid tenantId, PeopleScope scope, CancellationToken token);

    /// <summary>A page of the people who have a certificate, in the order asked (by name inside it), with how many they have and the latest.</summary>
    Task<CertificatePeople> PeopleAsync(Guid tenantId, CertificateFilter filter, ColumnOrder<CertificatePeopleColumn> order, int skip, CancellationToken token);

    Task<IReadOnlyList<PersonCertificate>> OfPersonAsync(Guid tenantId, Guid participantId, Guid? training, CancellationToken token);

    /// <summary>What the page shows, one line per PDF, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<CertificateZipEntry>> ZipEntriesAsync(Guid tenantId, CertificateFilter filter, int limit, CancellationToken token);
}
