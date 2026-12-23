using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The participants' records of a company, changed in the request's context and saved by <see cref="SaveAsync"/>.</summary>
public sealed class EfParticipantRecordStore(PlatformDbContext db, UserManager<PlatformIdentityUser> users) : IParticipantRecordStore
{
    private readonly Dictionary<Guid, PlatformIdentityUser> kept = [];

    public async Task<ParticipantProfile?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.People(tenantId.Value).SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null) return null;
        kept[user.Id] = user;
        return new ParticipantProfile(user.Id, user.RegistrationNumber, user.Email, user.Phone, user.UnitId, user.SectorId);
    }

    public async Task<IReadOnlyList<PlacedPerson>> PlacedAsync(
        TenantId tenantId,
        PeopleScope scope,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var found = await db.People(tenantId.Value).Within(scope).Where(user => userIds.Contains(user.Id)).ToListAsync(cancellationToken);
        var levels = await CompanyLevels.OfAsync(db, tenantId.Value, userIds, cancellationToken);
        foreach (var user in found) kept[user.Id] = user;
        return found.Select(user => new PlacedPerson(user.Id, levels.GetValueOrDefault(user.Id), user.UnitId, user.SectorId)).ToArray();
    }

    public Task<bool> RegistrationTakenAsync(TenantId tenantId, Guid userId, string registrationNumber, CancellationToken cancellationToken) =>
        db.People(tenantId.Value).AnyAsync(other => other.Id != userId && other.RegistrationNumber == registrationNumber, cancellationToken);

    public Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenantId.Value).AnyAsync(item => item.Id == unitId && item.IsActive, cancellationToken);

    public Task<bool> SectorOfferedAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid>? units,
        Guid sectorId,
        CancellationToken cancellationToken)
    {
        var sectors = db.CompanySectors.OfCompany(tenantId.Value).Where(item => item.Id == sectorId && item.IsActive);
        if (units is null) return sectors.AnyAsync(cancellationToken);
        var within = units.ToArray();
        return sectors.AnyAsync(item => db.CompanyUnitSectors.Any(link => link.SectorId == item.Id && within.Contains(link.UnitId)), cancellationToken);
    }

    public void Change(ParticipantProfile record)
    {
        var user = kept[record.Id];
        user.RegistrationNumber = record.RegistrationNumber;
        user.Email = record.Email;
        user.NormalizedEmail = record.Email is null ? null : users.NormalizeEmail(record.Email);
        user.Phone = record.Phone;
        user.UnitId = record.UnitId;
        user.SectorId = record.SectorId;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
    }

    public void Place(IReadOnlyCollection<Guid> userIds, PlacementField field, Guid? valueId)
    {
        foreach (var user in userIds.Select(id => kept[id]))
        {
            if (field == PlacementField.Unit) user.UnitId = valueId;
            else user.SectorId = valueId;
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
        }
    }

    public async Task SaveAsync(TenantId tenantId, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        // where a person is in a unit and a sector, that sector is one of that unit
        await PlacedSectorLinks.LinkPlacedAsync(db, tenantId.Value, cancellationToken);
    }
}
