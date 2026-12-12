namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificate templates of the company of the request and the company's certificate logo.</summary>
public interface ICertificateTemplateStore
{
    Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken);

    Task<StoredCertificateTemplate?> FindAsync(Guid templateId, CancellationToken cancellationToken);

    /// <summary>The logo the operation set for the company's certificates, as sent.</summary>
    Task<byte[]?> LogoAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The size of that logo, which versions its address; null without one.</summary>
    Task<int?> LogoSizeAsync(Guid companyId, CancellationToken cancellationToken);

    Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Whether the company is active, keeping it to change; its current template is read with it.</summary>
    Task<bool> ActiveAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Makes this the company's template (none: no template); not saved yet.</summary>
    void Replace(Guid companyId, StoredCertificateTemplate? next, DateTimeOffset createdAt);
}
