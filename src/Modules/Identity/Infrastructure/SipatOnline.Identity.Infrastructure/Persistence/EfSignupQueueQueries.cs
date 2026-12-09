using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupQueueQueries(PlatformDbContext db) : ISignupQueueQueries
{
    public async Task<SignupPulse> PulseAsync(Guid tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        var waiting = await SignupRequestScope.Pending(db, tenant, scope).AsNoTracking()
            .GroupBy(_ => 1).Select(group => new { Count = group.Count(), Latest = group.Max(item => item.CreatedAt) }).SingleOrDefaultAsync(cancellationToken);
        return new SignupPulse(waiting?.Count ?? 0, waiting?.Latest);
    }

    public async Task<IReadOnlyList<SignupQueueRow>> PendingAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, CancellationToken cancellationToken)
    {
        var query = SignupRequestScope.Pending(db, tenant, scope).AsNoTracking();
        if (linkId is not null) query = query.Where(item => item.LinkId == linkId);
        if (term is not null) query = query.Where(item => item.NameKey.Contains(term) || (item.RegistrationNumber != null && item.RegistrationNumber.Contains(term)));
        return await query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new SignupQueueRow(item.Id, item.Name, item.NameKey, item.RegistrationNumber, item.Email, item.Phone, item.UnitId, item.SectorId,
                item.Login, item.NormalizedLogin, item.LoginGenerated, item.LinkId, item.LinkName, item.CreatedAt, item.PictureVersion))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken) => db.SignupRoster.AnyAsync(line => line.TenantId == tenant, cancellationToken);

    public Task<Guid?> DoorIdAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.SignupLinks.AsNoTracking().Where(item => item.TenantId == tenant && item.AtLogin).Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);

    public async Task<SignupPlaceNames> PlaceNamesAsync(Guid tenant, CancellationToken cancellationToken) =>
        new(await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == tenant).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken),
            await db.CompanySectors.AsNoTracking().Where(item => item.TenantId == tenant).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken));

    public Task<byte[]?> PictureAsync(Guid requestId, Guid? tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        SignupRequestScope.Within(db.SignupRequests.AsNoTracking()
                .Where(item => item.Id == requestId && item.Status == SignupStatus.Pending && (tenant == null || item.TenantId == tenant)), scope)
            .Select(item => item.Picture).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(Guid tenant, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().Where(user => user.TenantId == tenant)
            .Select(user => new SignupKnownPerson(user.DisplayName, user.NormalizedEmployeeIdentifier, user.RegistrationNumber, user.UnitId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(Guid tenant, IReadOnlyCollection<string> registrations,
        CancellationToken cancellationToken)
    {
        var numbers = registrations.ToArray();
        return await db.SignupRoster.AsNoTracking().Where(line => line.TenantId == tenant && numbers.Contains(line.RegistrationNumber))
            .ToDictionaryAsync(line => line.RegistrationNumber, line => new SignupRosterMatch(line.Name, line.UserId), StringComparer.Ordinal, cancellationToken);
    }
}
