using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Infrastructure.Context;

namespace SipatOnline.Api.Middleware;

/// <summary>
/// The one door of a closed company (see <see cref="ClosedCompany"/>): collaborators and coordinators reach only their certificates, its
/// administrators only read, the operation passes. It runs right after the session is known to be of this company, so a
/// session open at midnight is refused on its next request, a video's position included.
/// </summary>
internal sealed class ClosedCompanyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;
        if (user.IsInRole(PlatformRoles.PlatformOperator) ||
            // a partner's manager inside one of its companies counts as its administrator: a closed one, they only read
            ClosedCompany.Lets(context.Request.Method, context.Request.Path, user.Identity?.IsAuthenticated is true,
                user.IsInRole(PlatformRoles.ClientAdmin) || PartnerActing.Is(context)) ||
            await ClosedCompany.RefusalAsync(context) is not { } refusal)
        {
            await next(context);
            return;
        }

        await refusal.ExecuteAsync(context);
    }
}
