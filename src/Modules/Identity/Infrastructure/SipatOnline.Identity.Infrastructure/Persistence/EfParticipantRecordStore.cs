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

    public async Task ChangeAsync(TenantId tenantId, ParticipantProfile record, CancellationToken cancellationToken)
    {
        var normalizedEmail = record.Email is null ? null : users.NormalizeEmail(record.Email);
        // whoever read them before (a sheet being imported) sees them changed
        var version = Guid.NewGuid().ToString();
        // written on the row itself: of whoever corrects their own record the request may keep an older copy, from the sign-in
        await db.People(tenantId.Value).Where(user => user.Id == record.Id).ExecuteUpdateAsync(set => set
            .SetProperty(user => user.RegistrationNumber, record.RegistrationNumber)
            .SetProperty(user => user.Email, record.Email)
            .SetProperty(user => user.NormalizedEmail, normalizedEmail)
            .SetProperty(user => user.Phone, record.Phone)
            .SetProperty(user => user.UnitId, record.UnitId)
            .SetProperty(user => user.SectorId, record.SectorId)
            .SetProperty(user => user.ConcurrencyStamp, version), cancellationToken);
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
