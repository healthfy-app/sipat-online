using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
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

    public async Task<(int Total, IReadOnlyList<SignupQueueRow> Rows)> PendingAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, int offset,
        int? take, CancellationToken cancellationToken)
    {
        var matching = Matching(tenant, scope, linkId, term);
        if (take is not { } size)
        {
            // everything: one read, and the total is what came
            var all = await Rows(Ordered(matching)).ToListAsync(cancellationToken);
            return (all.Count, all.Skip(offset).ToArray());
        }

        // a page: counted in the database, and only the page comes
        var total = await matching.CountAsync(cancellationToken);
        if (offset >= total) return (total, []);
        return (total, await Rows(Ordered(matching).Skip(offset).Take(size)).ToListAsync(cancellationToken));
    }

    public Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken) => db.SignupRoster.AnyAsync(line => line.TenantId == tenant, cancellationToken);

    public Task<Guid?> DoorIdAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.SignupLinks.AsNoTracking().OfCompany(tenant).Where(item => item.AtLogin).Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);

    public async Task<SignupPlaceNames> PlaceNamesAsync(Guid tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds,
        CancellationToken cancellationToken)
    {
        var units = unitIds.ToArray();
        var sectors = sectorIds.ToArray();
        return new(
            units.Length == 0 ? new Dictionary<Guid, string>() : await db.CompanyUnits.AsNoTracking().OfCompany(tenant).Where(item => units.Contains(item.Id))
                .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken),
            sectors.Length == 0 ? new Dictionary<Guid, string>() : await db.CompanySectors.AsNoTracking().OfCompany(tenant).Where(item => sectors.Contains(item.Id))
                .Select(item => new { item.Id, item.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken));
    }

    public Task<byte[]?> PictureAsync(Guid requestId, Guid? tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        SignupRequestScope.Within(db.SignupRequests.AsNoTracking()
                .Where(item => item.Id == requestId && item.Status == SignupStatus.Pending && (tenant == null || item.TenantId == tenant)), scope)
            .Select(item => item.Picture).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(Guid tenant, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking().OfCompany(tenant)
            .Select(user => new SignupKnownPerson(user.DisplayName, user.NormalizedEmployeeIdentifier, user.RegistrationNumber, user.UnitId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(Guid tenant, IReadOnlyCollection<string> registrations,
        CancellationToken cancellationToken)
    {
        var numbers = registrations.ToArray();
        return await db.SignupRoster.AsNoTracking().OfCompany(tenant).Where(line => numbers.Contains(line.RegistrationNumber))
            .ToDictionaryAsync(line => line.RegistrationNumber, line => new SignupRosterMatch(line.Name, line.UserId), StringComparer.Ordinal, cancellationToken);
    }

    private IQueryable<SignupRequestEntity> Matching(Guid tenant, PeopleScope scope, Guid? linkId, string? term)
    {
        var query = SignupRequestScope.Pending(db, tenant, scope).AsNoTracking();
        if (linkId is not null) query = query.Where(item => item.LinkId == linkId);
        if (term is not null) query = query.Where(item => item.NameKey.Contains(term) || (item.RegistrationNumber != null && item.RegistrationNumber.Contains(term)));
        return query;
    }

    private static IQueryable<SignupRequestEntity> Ordered(IQueryable<SignupRequestEntity> query) =>
        query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id);

    private static IQueryable<SignupQueueRow> Rows(IQueryable<SignupRequestEntity> query) =>
        query.Select(item => new SignupQueueRow(item.Id, item.Name, item.NameKey, item.RegistrationNumber, item.Email, item.Phone, item.UnitId, item.SectorId,
            item.Login, item.NormalizedLogin, item.LoginGenerated, item.LinkId, item.LinkName, item.CreatedAt, item.PictureVersion));
}
