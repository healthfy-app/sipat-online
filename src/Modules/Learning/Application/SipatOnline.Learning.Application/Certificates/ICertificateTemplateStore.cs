using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificate templates of the companies.</summary>
public interface ICertificateTemplateStore
{
    /// <summary>The template the company uses now; null without one.</summary>
    Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>One of the company's, the one it uses now or one it used before.</summary>
    Task<StoredCertificateTemplate?> FindAsync(Guid companyId, Guid templateId, CancellationToken cancellationToken);

    Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Whether the company is active, keeping it to change; its current template is read with it.</summary>
    Task<bool> ActiveAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Makes this the company's template (none: no template); not saved yet.</summary>
    void Replace(Guid companyId, StoredCertificateTemplate? next, DateTimeOffset createdAt);
}
