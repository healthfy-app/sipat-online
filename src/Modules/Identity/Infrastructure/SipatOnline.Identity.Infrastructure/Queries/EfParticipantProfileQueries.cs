using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>The participants' records of a company as the screens read them.</summary>
public sealed class EfParticipantProfileQueries(PlatformDbContext db) : IParticipantProfileQueries
{
    public async Task<IReadOnlyList<ParticipantProfile>> ProfilesAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken) =>
        await db.People(tenantId.Value).AsNoTracking().Within(scope)
            .Select(user => new ParticipantProfile(user.Id, user.RegistrationNumber, user.Email, user.Phone, user.UnitId, user.SectorId, null))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MovedCoordinator>> MovedCoordinatorsAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> moved,
        CancellationToken cancellationToken)
    {
        var tenant = tenantId.Value;
        var rows = await (from item in db.UnitCoordinators.AsNoTracking()
                          join unit in db.CompanyUnits.AsNoTracking() on item.UnitId equals unit.Id
                          join user in db.Users.AsNoTracking() on item.UserId equals user.Id
                          where item.TenantId == tenant && moved.Contains(item.UserId)
                          orderby unit.Name
                          select new { user.Id, user.DisplayName, user.UnitId, Coordinated = new CoordinatedUnit(unit.Id, unit.Name) })
            .ToListAsync(cancellationToken);
        var names = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenant)
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Name, cancellationToken);
        return rows.GroupBy(row => row.Id)
            .Where(group => group.All(row => row.Coordinated.Id != row.UnitId))
            .Select(group => new MovedCoordinator(
                group.Key,
                group.First().DisplayName,
                group.First().UnitId,
                group.First().UnitId is { } unit ? names.GetValueOrDefault(unit) : null,
                group.Select(row => row.Coordinated).ToArray()))
            .ToArray();
    }
}
