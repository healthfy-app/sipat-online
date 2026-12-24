using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The line of a company's history for what may be done in another's name: the site that sold it, the bank that paid.</summary>
internal static class CompanyLine
{
    public static AuditRecord Of(string actor, Guid companyId, string action, DateTimeOffset at, string? detail = null) =>
        new(actor, new TenantId(companyId), action, CompanyAuditActions.Subject, companyId.ToString("D"), at, detail);
}
