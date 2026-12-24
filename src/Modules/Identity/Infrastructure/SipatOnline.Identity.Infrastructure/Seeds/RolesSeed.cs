using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The profiles an account can have.</summary>
public sealed class RolesSeed(RoleManager<IdentityRole<Guid>> roles) : IDatabaseSeed
{
    private static readonly string[] Names =
        [PlatformRoles.ClientAdmin, PlatformRoles.Participant, PlatformRoles.PlatformOperator, PlatformRoles.PartnerManager];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var name in Names)
        {
            if (await roles.RoleExistsAsync(name)) continue;
            var role = new IdentityRole<Guid> { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpperInvariant() };
            (await roles.CreateAsync(role)).OrThrow($"Could not initialize role {name}");
        }
    }
}
