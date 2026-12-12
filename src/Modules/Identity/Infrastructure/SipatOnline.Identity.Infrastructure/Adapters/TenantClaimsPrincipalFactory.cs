using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Adapters;

public sealed class TenantClaimsPrincipalFactory(
    UserManager<PlatformIdentityUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    PlatformDbContext dbContext,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<PlatformIdentityUser, IdentityRole<Guid>>(
        userManager,
        roleManager,
        options)
{
    public const string TenantIdClaimType = "sipat:tenant_id";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(PlatformIdentityUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.TenantId is { } tenantId)
        {
            identity.AddClaim(new Claim(TenantIdClaimType, tenantId.ToString("D")));
            // the session only says that there are units; which ones they are is read in each request (EfCompanyReach)
            if (!identity.HasClaim(Options.ClaimsIdentity.RoleClaimType, PlatformRoles.ClientAdmin) &&
                await dbContext.UnitCoordinators.AsNoTracking().AnyAsync(item => item.UserId == user.Id && item.TenantId == tenantId))
            {
                identity.AddClaim(new Claim(Options.ClaimsIdentity.RoleClaimType, PlatformRoles.Coordinator));
            }
        }

        return identity;
    }
}
