using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The certificates of a company as its administration reads them, only of the people of the scope.</summary>
public interface ICompanyCertificateQueries
{
    /// <summary>Every certificate, with where its person is now: the page puts them in the tree unit / sector / person.</summary>
    Task<IReadOnlyList<CompanyCertificate>> ListAsync(Guid tenantId, PeopleScope scope, CancellationToken token);

    /// <summary>A page of the people who have a certificate, by name, with how many they have and the latest.</summary>
    Task<CertificatePeople> PeopleAsync(Guid tenantId, CertificateFilter filter, int skip, CancellationToken token);

    Task<IReadOnlyList<PersonCertificate>> OfPersonAsync(Guid tenantId, Guid participantId, Guid? training, CancellationToken token);

    /// <summary>What the page shows, one line per PDF, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<CertificateZipEntry>> ZipEntriesAsync(Guid tenantId, CertificateFilter filter, int limit, CancellationToken token);
}
