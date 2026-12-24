using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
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
            ClosedCompany.Lets(context, administrator: user.IsInRole(PlatformRoles.ClientAdmin) || PartnerActing.Is(context)) ||
            await RefusalAsync(context) is not { } refusal)
        {
            await next(context);
            return;
        }

        await refusal.ExecuteAsync(context);
    }

    /// <summary>
    /// The refusal for the company of the request when it is closed today; null while it is open, or with no company. The
    /// services are asked for only here, since most requests never get this far.
    /// </summary>
    private static async Task<IResult?> RefusalAsync(HttpContext context)
    {
        var services = context.RequestServices;
        if (services.GetRequiredService<ITenantContext>().CurrentTenantId is not { IsEmpty: false } company) return null;
        var reader = services.GetRequiredService<ICompanyAccessReader>();
        var access = await reader.GetAsync(company.Value, context.RequestAborted);
        if (!access.IsClosed(Brasilia.Today(services.GetRequiredService<TimeProvider>()))) return null;
        return ClosedCompany.Refused(access.Until!.Value, await reader.NameAsync(company.Value, context.RequestAborted));
    }
}
