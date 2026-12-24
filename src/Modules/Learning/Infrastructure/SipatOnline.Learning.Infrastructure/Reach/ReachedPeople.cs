using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Infrastructure.Reach;

/// <summary>The people whoever asks reaches: everyone for the operation and the administrator, those of their units for a coordinator.</summary>
public sealed class ReachedPeople(PlatformDbContext db, ICompanyReach companyReach) : IReachedPeople
{
    public async Task<bool> ReachesAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var reached = (await companyReach.CurrentAsync(token)).Narrow(PeopleScope.Everyone);
        return await db.Users.OfCompany(tenantId).Where(item => item.Id == participantId).Within(reached).AnyAsync(token);
    }
}
