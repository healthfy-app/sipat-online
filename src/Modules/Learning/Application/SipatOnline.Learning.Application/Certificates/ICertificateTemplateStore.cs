namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificate templates of the company of the request.</summary>
public interface ICertificateTemplateStore
{
    Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken);

    Task<StoredCertificateTemplate?> FindAsync(Guid templateId, CancellationToken cancellationToken);

    Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Whether the company is active, keeping it to change; its current template is read with it.</summary>
    Task<bool> ActiveAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Makes this the company's template (none: no template); not saved yet.</summary>
    void Replace(Guid companyId, StoredCertificateTemplate? next, DateTimeOffset createdAt);
}
