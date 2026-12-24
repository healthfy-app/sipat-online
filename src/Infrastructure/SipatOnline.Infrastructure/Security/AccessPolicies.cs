using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Context;

namespace SipatOnline.Infrastructure.Security;

/// <summary>Who goes through each door of the API, by name.</summary>
public static class AccessPolicies
{
    public static void Add(AuthorizationOptions options)
    {
        options.AddPolicy("ManagePlatform", policy => policy.RequireRole(PlatformRoles.PlatformOperator));
        // what is of the whole company: its administrators, the operation inside it, and the manager of its partner
        options.AddPolicy("ManageCompany", policy => policy.RequireAssertion(context =>
            context.User.IsInRole(PlatformRoles.ClientAdmin) || context.User.IsInRole(PlatformRoles.PlatformOperator) ||
            PartnerActing.Is(context.Resource as HttpContext)));
        // what is of the units: the coordinators too, and what is behind the door reaches only theirs (ICompanyReach)
        options.AddPolicy("ManageUnits", policy => policy.RequireAssertion(context =>
            context.User.IsInRole(PlatformRoles.ClientAdmin) || context.User.IsInRole(PlatformRoles.PlatformOperator) ||
            context.User.IsInRole(PlatformRoles.Coordinator) || PartnerActing.Is(context.Resource as HttpContext)));
        // a partner's panel: its managers, and the operation seeing as it (reading only, PartnerViewMiddleware)
        options.AddPolicy("SeePartner", policy => policy.RequireRole(PlatformRoles.PartnerManager, PlatformRoles.PlatformOperator));
        options.AddPolicy("ManagePartner", policy => policy.RequireRole(PlatformRoles.PartnerManager));
        // a company's chat from outside it: the operation, and the manager of its partner (only reading, PartnerAllowList)
        options.AddPolicy("ReadCompanyChat", policy => policy.RequireAssertion(context =>
            context.User.IsInRole(PlatformRoles.PlatformOperator) || PartnerActing.Is(context.Resource as HttpContext)));
        options.AddPolicy("ParticipateInLearning", policy => policy.RequireRole(PlatformRoles.Participant));
    }
}
