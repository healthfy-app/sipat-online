using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

public sealed class CompanyLooks(ICompanyBrandingQueries companies) : ICompanyLooks
{
    public async Task<CompanyLook> ShownAsync(TenantId company, CancellationToken cancellationToken)
    {
        var view = await companies.FindAsync(company, cancellationToken)
            ?? throw new InvalidOperationException($"There is no company {company.Value:D} to show the look of.");
        var shown = ShownBranding.Of(view);
        return new CompanyLook(shown.LogoReference, shown.PrimaryColor.Value);
    }
}
