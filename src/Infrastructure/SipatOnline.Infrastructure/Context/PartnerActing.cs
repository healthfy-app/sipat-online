using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Context;

/// <summary>
/// The manager of a partner working inside one of its companies: signed in at the partner's address, with the company
/// header checked by the company context. Read from the request on every ask, never written into the sign-in: what they may
/// do there is PartnerAllowList's, and inside it they count as the company's administrator.
/// </summary>
public static class PartnerActing
{
    public static bool Is(HttpContext? context) =>
        context is not null && context.User.IsInRole(PlatformRoles.PartnerManager) &&
        context.RequestServices.GetService<ITenantContext>() is { PartnerPortalId: { } partner, CurrentTenantId: { } company } &&
        company != partner;
}
