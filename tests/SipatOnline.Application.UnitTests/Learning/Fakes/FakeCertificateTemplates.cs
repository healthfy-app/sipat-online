using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The templates of one company: the one it uses now, and the ones it used before.</summary>
internal sealed class FakeCertificateTemplates : ICertificateTemplateStore
{
    public StoredCertificateTemplate? Current { get; set; }

    public List<StoredCertificateTemplate> Before { get; } = [];

    /// <summary>How many times a template was asked for.</summary>
    public int Reads { get; private set; }

    public Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(Current);

    public Task<StoredCertificateTemplate?> FindAsync(Guid companyId, Guid templateId, CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult(Current?.Id == templateId ? Current : Before.Find(template => template.Id == templateId));
    }

    public Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(new CertificateCompany("Cedro", null));

    public Task<bool> ActiveAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(true);

    public void Replace(Guid companyId, StoredCertificateTemplate? next, DateTimeOffset createdAt) => Current = next;
}
