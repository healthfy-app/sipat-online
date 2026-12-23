using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Infrastructure.Context;

namespace SipatOnline.Api.Middleware.Partners;

/// <summary>
/// The manager of a partner inside one of its companies goes only through the doors of <see cref="PartnerAllowList"/>.
/// Any other is a company door that is not there for them: 404, the same as a company that is not theirs.
/// </summary>
internal sealed class PartnerGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!PartnerActing.Is(context))
        {
            await next(context);
            return;
        }

        var key = context.GetEndpoint() is RouteEndpoint endpoint
            ? PartnerAllowList.KeyOf(context.Request.Method, endpoint.RoutePattern.RawText)
            : null;
        if (key is null || !PartnerAllowList.Doors.Contains(key) ||
            (PartnerAllowList.AdministratorTargets.Contains(key) && await IsAdministratorAsync(context)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { title = "Empresa não encontrada." }, context.RequestAborted);
            return;
        }

        await next(context);
    }

    /// <summary>
    /// Whether the person of the route administrates the company; a person who is not of it is the route's to refuse. The
    /// accounts are asked for here and not injected: every request crosses this gate, and almost none needs them.
    /// </summary>
    private static async Task<bool> IsAdministratorAsync(HttpContext context)
    {
        if (!Guid.TryParse(context.GetRouteValue("userId")?.ToString(), out var user) ||
            context.RequestServices.GetRequiredService<ITenantContext>().CurrentTenantId is not { } company) return true;
        return await context.RequestServices.GetRequiredService<ICompanyAccountStore>().IsAdministratorAsync(company, user, context.RequestAborted);
    }
}
