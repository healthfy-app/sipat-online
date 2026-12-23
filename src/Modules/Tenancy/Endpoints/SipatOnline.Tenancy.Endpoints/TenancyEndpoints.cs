using Microsoft.AspNetCore.Routing;
using SipatOnline.Tenancy.Endpoints.Appearance;
using SipatOnline.Tenancy.Endpoints.Branding;
using SipatOnline.Tenancy.Endpoints.Companies;
using SipatOnline.Tenancy.Endpoints.Entries;
using SipatOnline.Tenancy.Endpoints.Finance;
using SipatOnline.Tenancy.Endpoints.Letters;
using SipatOnline.Tenancy.Endpoints.Market;
using SipatOnline.Tenancy.Endpoints.Orders;
using SipatOnline.Tenancy.Endpoints.Partners;
using SipatOnline.Tenancy.Endpoints.Payments;
using SipatOnline.Tenancy.Endpoints.Platform;
using SipatOnline.Tenancy.Endpoints.Quotes;

namespace SipatOnline.Tenancy.Endpoints;

/// <summary>The routes of the Tenancy module. The host maps them with one call.</summary>
public static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints) => endpoints
        .MapPlatformCompanyEndpoints()
        .MapCompanyCapabilitiesEndpoints()
        .MapTenantBrandingEndpoints()
        .MapTenantAppearanceEndpoints()
        .MapTenantImageEndpoints()
        .MapQuoteRequestEndpoints()
        .MapMarketCompanyEndpoints()
        .MapCompanyLetterEndpoints()
        .MapSiteOrderEndpoints()
        .MapFinanceEndpoints()
        .MapPaymentAccountEndpoints()
        .MapEntryEndpoints()
        .MapPartnerPanelEndpoints()
        .MapPartnerOperationEndpoints()
        .MapPartnerApplicationEndpoints();
}
