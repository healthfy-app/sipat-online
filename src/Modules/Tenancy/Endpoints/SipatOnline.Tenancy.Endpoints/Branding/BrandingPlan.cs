using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application;

namespace SipatOnline.Tenancy.Endpoints.Branding;

/// <summary>Logo and colors of its own are for the plans that have them: the refusal of the two routes that change them.</summary>
internal static class BrandingPlan
{
    public static async Task<IResult?> RefusalAsync(ICompanyPlans plans, CancellationToken cancellationToken) =>
        (await plans.CapabilitiesAsync(cancellationToken)).CustomBranding
            ? null
            : PlanGate.Refused(PlanFeature.Branding, TenancyErrors.BrandingUnavailable.Message, TenancyErrors.BrandingUnavailable.Code);
}
