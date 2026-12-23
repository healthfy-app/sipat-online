using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The administrator of the first company.</summary>
public sealed class FirstAdministratorSeed(
    SeededAccounts accounts, IOptions<BootstrapAdminOptions> settings, IOptions<TenantRuntimeOptions> firstCompany) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var administrator = settings.Value;
        if (administrator.IsLeftOut) return;

        var companyId = firstCompany.Value.Id;
        if (companyId == Guid.Empty)
            throw new InvalidOperationException("The bootstrap administrator belongs to the first tenant: configure the first tenant or leave the bootstrap administrator out.");
        if (administrator.Password is not { } password) throw new InvalidOperationException("The bootstrap administrator configuration is invalid.");

        await accounts.EnsureAsync(
            new SeededAccount("bootstrap administrator", companyId, administrator.LoginIdentifier, administrator.DisplayName, password, PlatformRoles.ClientAdmin),
            cancellationToken);
    }
}
