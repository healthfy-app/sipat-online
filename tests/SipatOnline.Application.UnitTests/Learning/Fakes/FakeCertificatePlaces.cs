using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Where the PDFs of the certificates of the test are; every one of the same person, in the same unit.</summary>
internal sealed class FakeCertificatePlaces(Guid company, DateTimeOffset issuedAt) : ICertificatePlaces
{
    private readonly List<CertificatePlace> places = [];

    public CertificatePlace this[Guid certificateId] => places.Single(place => place.Id == certificateId);

    public CertificatePlace Add(Guid certificateId, string? archiveKey)
    {
        places.Add(At(certificateId, archiveKey));
        return places[^1];
    }

    public Task<IReadOnlyList<CertificatePlace>> NotSavedAsync(CancellationToken token) =>
        Task.FromResult<IReadOnlyList<CertificatePlace>>([.. places.Where(place => place.ArchiveKey is null)]);

    public Task<IReadOnlyList<CertificatePlace>> SavedAsync(int skip, int take, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<CertificatePlace>>([.. places.Where(place => place.ArchiveKey is not null).Skip(skip).Take(take)]);

    public Task SetAsync(Guid certificateId, string archiveKey, CancellationToken token)
    {
        places[places.FindIndex(place => place.Id == certificateId)] = At(certificateId, archiveKey);
        return Task.CompletedTask;
    }

    private CertificatePlace At(Guid id, string? archiveKey) => new()
    {
        Id = id,
        TenantId = company,
        ArchiveKey = archiveKey,
        IssuedAt = issuedAt,
        EventTitle = "SIPAT",
        CompanyKey = "cedro",
        DisplayName = "Ana",
        EmployeeIdentifier = "1",
        UnitName = "Matriz",
    };
}
