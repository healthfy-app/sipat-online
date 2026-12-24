using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The login writes the company into the session, and every request reads how far whoever asks reaches. Both come from
/// the Identity module, registered after the framework's own defaults. Needs no database.
/// </summary>
public sealed class IdentityWiringTests
{
    [Fact]
    public async Task The_session_s_claims_and_the_company_reach_come_from_the_identity_module()
    {
        await using var factory = new SipatOnlineApiFactory();
        using var scope = factory.Services.CreateScope();

        Assert.IsType<TenantClaimsPrincipalFactory>(
            scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<PlatformIdentityUser>>());
        Assert.IsType<EfCompanyReach>(scope.ServiceProvider.GetRequiredService<ICompanyReach>());
    }
}
