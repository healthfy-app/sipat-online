using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;

namespace SipatOnline.Api;

/// <summary>
/// The manager of a partner inside one of its companies goes only through the doors of <see cref="PartnerAllowList"/>.
/// Any other is a company door that is not there for them: 404, the same as a company that is not theirs.
/// </summary>
public sealed class PartnerGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, PlatformDbContext db)
    {
        if (!context.User.IsInRole(PlatformRoles.ActingPartner))
        {
            await next(context);
            return;
        }

        var key = context.GetEndpoint() is RouteEndpoint endpoint
            ? PartnerAllowList.KeyOf(context.Request.Method, endpoint.RoutePattern.RawText)
            : null;
        if (key is null || !PartnerAllowList.Doors.Contains(key) ||
            (PartnerAllowList.AdministratorTargets.Contains(key) && await IsAdministratorAsync(context, db)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { title = "Empresa não encontrada." }, context.RequestAborted);
            return;
        }

        await next(context);
    }

    private static async Task<bool> IsAdministratorAsync(HttpContext context, PlatformDbContext db)
    {
        if (!Guid.TryParse(context.GetRouteValue("userId")?.ToString(), out var user)) return true;
        var role = PlatformRoles.ClientAdmin.ToUpperInvariant();
        return await db.UserRoles.AnyAsync(link => link.UserId == user &&
            db.Roles.Any(item => item.Id == link.RoleId && item.NormalizedName == role), context.RequestAborted);
    }
}
