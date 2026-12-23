using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The lines read for a merge stay tracked until it is saved.</summary>
public sealed class EfSignupRosterStore(PlatformDbContext db) : ISignupRosterStore
{
    private Dictionary<Guid, SignupRosterEntity> tracked = [];

    public async Task<SignupRosterPage> PageAsync(TenantId tenant, string? search, bool missingOnly, int offset, int pageSize, CancellationToken cancellationToken)
    {
        var lines = db.SignupRoster.AsNoTracking().OfCompany(tenant.Value);
        var total = await lines.CountAsync(cancellationToken);
        var claimed = await lines.CountAsync(line => line.UserId != null, cancellationToken);
        if (missingOnly) lines = lines.Where(line => line.UserId == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            lines = lines.Where(line => line.Name.ToLower().Contains(term) || line.RegistrationNumber.ToLower().Contains(term));
        }

        var items = await lines.OrderBy(line => line.Name).ThenBy(line => line.Id).Skip(Math.Max(0, offset)).Take(pageSize)
            .Select(line => new SignupRosterLine(line.Id, line.Name, line.RegistrationNumber,
                db.CompanyUnits.Where(unit => unit.Id == line.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                db.CompanySectors.Where(sector => sector.Id == line.SectorId).Select(sector => sector.Name).FirstOrDefault(), line.ClaimedAt))
            .ToListAsync(cancellationToken);
        return new SignupRosterPage(items, total, claimed);
    }

    public async Task<SignupRosterBook> BookAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        var known = await db.SignupRoster.OfCompany(tenant.Value).ToListAsync(cancellationToken);
        tracked = known.ToDictionary(line => line.Id);
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenant.Value).Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(tenant.Value).Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, cancellationToken);
        var people = await db.Users.AsNoTracking().OfCompany(tenant.Value)
            .Select(user => new { user.Id, user.RegistrationNumber, user.NormalizedEmployeeIdentifier }).ToListAsync(cancellationToken);
        var byRegistration = people.Where(user => user.RegistrationNumber != null).GroupBy(user => user.RegistrationNumber!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.Ordinal);
        var byLogin = people.ToDictionary(user => user.NormalizedEmployeeIdentifier, user => user.Id, StringComparer.Ordinal);
        return new SignupRosterBook(
            known.ToDictionary(line => line.RegistrationNumber, line => new SignupRosterEntry(line.Id, line.RegistrationNumber, line.Name, line.UnitId, line.SectorId,
                line.UserId, line.ClaimedAt), StringComparer.Ordinal),
            units, sectors, byRegistration, byLogin);
    }

    public void Stage(TenantId tenant, IReadOnlyList<SignupRosterEntry> changed, IReadOnlyList<SignupRosterEntry> added, DateTimeOffset now)
    {
        foreach (var entry in changed)
        {
            var line = tracked[entry.Id];
            (line.Name, line.UnitId, line.SectorId) = (entry.Name, entry.UnitId, entry.SectorId);
        }

        db.SignupRoster.AddRange(added.Select(entry => new SignupRosterEntity
        {
            Id = entry.Id,
            TenantId = tenant.Value,
            RegistrationNumber = entry.Registration,
            Name = entry.Name,
            UnitId = entry.UnitId,
            SectorId = entry.SectorId,
            CreatedAt = now,
            UserId = entry.UserId,
            ClaimedAt = entry.UserId is null ? null : now
        }));
    }

    public async Task<bool> RemoveLineAsync(TenantId tenant, Guid lineId, CancellationToken cancellationToken)
    {
        var line = await db.SignupRoster.OfCompany(tenant.Value).SingleOrDefaultAsync(item => item.Id == lineId, cancellationToken);
        if (line is null) return false;
        db.SignupRoster.Remove(line);
        return true;
    }

    public Task<int> ClearAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.SignupRoster.OfCompany(tenant.Value).ExecuteDeleteAsync(cancellationToken);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
            || exception.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            // someone else was saving the list: nothing of this one stays (any other failure goes up to the log)
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
