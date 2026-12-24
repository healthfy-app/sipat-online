using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>The certificate templates of the companies.</summary>
public interface ICertificateTemplateStore
{
    /// <summary>The template the company uses now; null without one.</summary>
    Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>One of the company's, the one it uses now or one it used before.</summary>
    Task<StoredCertificateTemplate?> FindAsync(Guid companyId, Guid templateId, CancellationToken cancellationToken);

    Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Nobody else changes the company's template until the caller's transaction ends. False when there is no such company,
    /// or it is not active.
    /// </summary>
    Task<bool> HoldAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes these the pictures of the company's template, kept by the commit of the caller's transaction: a new template
    /// every time, or none when there is no picture. It answers the template as it is now.
    /// </summary>
    Task<StoredCertificateTemplate?> ReplaceAsync(Guid companyId, CertificateTemplate next, CancellationToken cancellationToken);
}
