using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;

/// <summary>A company with so many certificates, and the last question it was asked.</summary>
internal sealed class FakeCompanyCertificates(int certificates) : ICompanyCertificateQueries
{
    public PeopleScope? Scope { get; private set; }

    public CertificateFilter? Filter { get; private set; }

    /// <summary>How many it was asked for at most.</summary>
    public int? Limit { get; private set; }

    public Task<IReadOnlyList<CompanyCertificate>> ListAsync(Guid tenantId, PeopleScope scope, CancellationToken token)
    {
        Scope = scope;
        return Task.FromResult<IReadOnlyList<CompanyCertificate>>([]);
    }

    public Task<CertificatePeople> PeopleAsync(Guid tenantId, CertificateFilter filter, ColumnOrder<CertificatePeopleColumn> order, int skip, CancellationToken token)
    {
        (Filter, Scope) = (filter, filter.Scope);
        return Task.FromResult(new CertificatePeople([], 0, certificates, false, null));
    }

    public Task<IReadOnlyList<PersonCertificate>> OfPersonAsync(Guid tenantId, Guid participantId, Guid? training, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PersonCertificate>>([]);

    public Task<IReadOnlyList<CertificateZipEntry>> ZipEntriesAsync(Guid tenantId, CertificateFilter filter, int limit, CancellationToken token)
    {
        (Filter, Scope, Limit) = (filter, filter.Scope, limit);
        return Task.FromResult<IReadOnlyList<CertificateZipEntry>>(
            [.. Enumerable.Range(1, Math.Min(certificates, limit)).Select(number => new CertificateZipEntry(Guid.NewGuid(), $"Pessoa {number}", "SIPAT", null, null))]);
    }
}
