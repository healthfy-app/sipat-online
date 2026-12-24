using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>Checks a logo with the platform's PNG reader, and notes in the log when a company's logo is turned down.</summary>
public sealed class PngLogo(ITenantContext tenantContext, ILogger<PngLogo> logger) : ILogoValidator
{
    public bool IsValid(byte[] png)
    {
        if (PngLogoValidator.IsValid(png, TenantImageLimits.LogoMaximumBytes, TenantImageLimits.LogoMaximumPixels)) return true;
        logger.LogWarning("Invalid portal logo rejected for company {CompanyId}", tenantContext.CurrentTenantId?.Value);
        return false;
    }
}
