using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Context;

/// <summary>Who is asking, from the session of the request; no one outside a request.</summary>
public sealed class HttpCurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    // the manager of a partner inside one of its companies is its administrator there (PartnerActing)
    public bool IsInRole(string role) => User?.IsInRole(role) is true ||
        (role is PlatformRoles.ActingPartner or PlatformRoles.ClientAdmin && PartnerActing.Is(httpContextAccessor.HttpContext));
}
