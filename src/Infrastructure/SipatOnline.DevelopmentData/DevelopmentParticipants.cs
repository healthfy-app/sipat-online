using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.DevelopmentData;

/// <summary>The people who take the trainings of the development companies.</summary>
public sealed class DevelopmentParticipants(PlatformDbContext db, UserManager<PlatformIdentityUser> users, TimeProvider clock)
{
    public Task<PlatformIdentityUser?> FindAsync(Guid companyId, LoginIdentifier login, CancellationToken token) =>
        db.Users.OfCompany(companyId).SingleOrDefaultAsync(user => user.NormalizedEmployeeIdentifier == login.NormalizedValue, token);

    /// <summary>Makes the account when there is none. One that is there keeps its name and password, and is made a participant.</summary>
    public async Task<Guid> EnsureAsync(Guid companyId, LoginIdentifier login, DisplayName name, string password, CancellationToken token)
    {
        if (await FindAsync(companyId, login, token) is { } stored)
        {
            if (!await users.IsInRoleAsync(stored, PlatformRoles.Participant)) await MakeParticipantAsync(stored);
            return stored.Id;
        }

        var account = NewAccountRow.Of(Guid.NewGuid(), companyId, login.Value, login.NormalizedValue, name.Value, clock.GetUtcNow());
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        (await users.CreateAsync(account, password)).OrThrow($"Could not create the development participant {login.Value}");
        await MakeParticipantAsync(account);
        await transaction.CommitAsync(token);
        return account.Id;
    }

    private async Task MakeParticipantAsync(PlatformIdentityUser account) =>
        (await users.AddToRoleAsync(account, PlatformRoles.Participant)).OrThrow($"Could not make {account.EmployeeIdentifier} a participant");
}
