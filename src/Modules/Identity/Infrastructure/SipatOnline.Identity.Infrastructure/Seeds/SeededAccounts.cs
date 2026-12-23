using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>Makes the accounts the settings name. One that is already there stays as it is, password included, and only gets the profile it must have.</summary>
public sealed class SeededAccounts(PlatformDbContext dbContext, UserManager<PlatformIdentityUser> users, TimeProvider clock)
{
    public async Task EnsureAsync(SeededAccount wanted, CancellationToken cancellationToken)
    {
        var login = LoginIdentifier.Create(wanted.Login);
        var name = DisplayName.Create(wanted.Name);
        if (!login.IsSuccess || !name.IsSuccess) throw new InvalidOperationException($"The {wanted.Who} configuration is invalid.");

        var stored = await dbContext.Users.SingleOrDefaultAsync(
            user => user.TenantId == wanted.CompanyId && user.NormalizedEmployeeIdentifier == login.Value.NormalizedValue, cancellationToken);
        if (stored is not null)
        {
            if (!await users.IsInRoleAsync(stored, wanted.Role)) await GiveRoleAsync(stored, wanted);
            return;
        }

        var account = NewAccountRow.Of(
            Guid.NewGuid(), wanted.CompanyId, login.Value.Value, login.Value.NormalizedValue, name.Value.Value, clock.GetUtcNow());
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        (await users.CreateAsync(account, wanted.Password)).OrThrow($"Could not create {wanted.Who}");
        await GiveRoleAsync(account, wanted);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task GiveRoleAsync(PlatformIdentityUser account, SeededAccount wanted) =>
        (await users.AddToRoleAsync(account, wanted.Role)).OrThrow($"Could not grant {wanted.Who} role");
}
