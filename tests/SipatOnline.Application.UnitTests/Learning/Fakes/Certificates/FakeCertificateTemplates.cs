using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;

/// <summary>The templates of one company: the one it uses now, and the ones it used before.</summary>
/// <param name="journal">Where each step goes, for the tests that tell their order.</param>
internal sealed class FakeCertificateTemplates(List<string>? journal = null) : ICertificateTemplateStore
{
    /// <summary>Whether the company is there, and active.</summary>
    public bool Active { get; set; } = true;

    /// <summary>What another person ends up doing to the template while this one waits for their turn.</summary>
    public Action? WhileWaiting { get; set; }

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

    public Task<bool> HoldAsync(Guid companyId, CancellationToken cancellationToken)
    {
        journal?.Add("template:held");
        WhileWaiting?.Invoke();
        return Task.FromResult(Active);
    }

    public Task<StoredCertificateTemplate?> ReplaceAsync(Guid companyId, CertificateTemplate next, CancellationToken cancellationToken)
    {
        journal?.Add("template");
        Current = next == CertificateTemplate.Empty ? null : new StoredCertificateTemplate(Guid.NewGuid(), next);
        return Task.FromResult(Current);
    }
}
