using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Domain.Participants;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfParticipantRecordStore(PlatformDbContext db, UserManager<PlatformIdentityUser> users) : IParticipantRecordStore
{
    public Task<ParticipantProfile?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        db.People(tenantId.Value).Where(user => user.Id == userId)
            .Select(user => new ParticipantProfile(user.Id, user.RegistrationNumber, user.Email, user.Phone, user.UnitId, user.SectorId, null))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PlacedPerson>> HoldAsync(
        TenantId tenantId,
        PeopleScope scope,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var (company, chosen) = (tenantId.Value, userIds.ToArray());
        // always in the same order, so that two moves of the same people never wait for each other
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM identity."Users" WHERE "TenantId" = {company} AND "Id" = ANY({chosen}) ORDER BY "Id" FOR NO KEY UPDATE""", cancellationToken);
        var found = await db.People(tenantId.Value).Within(scope).Where(user => userIds.Contains(user.Id))
            .Select(user => new { user.Id, user.UnitId, user.SectorId }).ToListAsync(cancellationToken);
        var levels = await CompanyLevels.OfAsync(db, tenantId.Value, userIds, cancellationToken);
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

    public async Task ChangeAsync(TenantId tenantId, ParticipantProfile record, CancellationToken cancellationToken)
    {
        var user = await db.People(tenantId.Value).SingleAsync(item => item.Id == record.Id, cancellationToken);
        user.RegistrationNumber = record.RegistrationNumber;
        user.Email = record.Email;
        user.NormalizedEmail = record.Email is null ? null : users.NormalizeEmail(record.Email);
        user.Phone = record.Phone;
        user.UnitId = record.UnitId;
        user.SectorId = record.SectorId;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        await db.SaveChangesAsync(cancellationToken);
        await PlacedSectorLinks.LinkPlacedAsync(db, tenantId.Value, cancellationToken);
    }

    public async Task PlaceAsync(
        TenantId tenantId, IReadOnlyCollection<Guid> userIds, PlacementField field, Guid? valueId, CancellationToken cancellationToken)
    {
        var people = db.People(tenantId.Value).Where(user => userIds.Contains(user.Id));
        // whoever read them before (a sheet being imported) sees them changed
        var version = Guid.NewGuid().ToString();
        await (field == PlacementField.Unit
            ? people.ExecuteUpdateAsync(set => set.SetProperty(user => user.UnitId, valueId).SetProperty(user => user.ConcurrencyStamp, version), cancellationToken)
            : people.ExecuteUpdateAsync(set => set.SetProperty(user => user.SectorId, valueId).SetProperty(user => user.ConcurrencyStamp, version), cancellationToken));
        await PlacedSectorLinks.LinkPlacedAsync(db, tenantId.Value, cancellationToken);
    }
}
