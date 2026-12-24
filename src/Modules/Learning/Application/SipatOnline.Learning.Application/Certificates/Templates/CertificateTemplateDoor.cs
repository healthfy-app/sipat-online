using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>Whose certificate template is seen or changed: the company of the request.</summary>
public sealed class CertificateTemplateDoor(ITenantContext tenant, ICompanyPlans plans)
{
    /// <summary>The company to look at, on any plan.</summary>
    public Result<Guid> Company() =>
        tenant.CurrentTenantId is { } company ? Result<Guid>.Success(company.Value) : CertificateTemplateErrors.CompanyRequired;

    /// <summary>Whether its certificates carry pictures of its own (Ouro and above).</summary>
    public async Task<bool> PersonalizedAsync(CancellationToken cancellationToken) =>
        (await plans.CapabilitiesAsync(cancellationToken)).CustomCertificate;

    /// <summary>
    /// The company whose template may change. The plan holds the operation back too: what it put there would show on no
    /// certificate.
    /// </summary>
    public async Task<Result<Guid>> ToChangeAsync(CancellationToken cancellationToken)
    {
        var company = Company();
        return company.IsSuccess && !await PersonalizedAsync(cancellationToken) ? CertificateTemplateErrors.NotInPlan : company;
    }
}
