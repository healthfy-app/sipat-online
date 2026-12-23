using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>
/// A company admin also takes the trainings: the admins created before that rule get the Participant role here.
/// Their days arrive on the first visit to "Meus treinamentos".
/// </summary>
public sealed class AdministratorsTakeTrainingsSeed(PlatformDbContext dbContext, UserManager<PlatformIdentityUser> users) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var participantRole = PlatformRoles.Participant.ToUpperInvariant();
        var administrators = await dbContext.Users.OnlyAdministrators(dbContext)
            .Where(user => !dbContext.UserRoles.Any(link => link.UserId == user.Id &&
                dbContext.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participantRole)))
            .ToListAsync(cancellationToken);
        foreach (var administrator in administrators)
            (await users.AddToRoleAsync(administrator, PlatformRoles.Participant)).OrThrow("Could not make an admin a participant");
    }
}
