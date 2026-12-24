using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupRosterStore(PlatformDbContext db) : ISignupRosterStore
{
    public async Task<SignupRosterPage> PageAsync(TenantId tenant, string? search, bool missingOnly, int offset, int pageSize, CancellationToken cancellationToken)
    {
        var lines = db.SignupRoster.AsNoTracking().OfCompany(tenant.Value);
        var total = await lines.CountAsync(cancellationToken);
        var claimed = await lines.CountAsync(line => line.UserId != null, cancellationToken);
        if (missingOnly) lines = lines.Where(line => line.UserId == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = SearchPattern.Containing(search);
            lines = lines.Where(line =>
                EF.Functions.ILike(line.Name, pattern, SearchPattern.Escape) || EF.Functions.ILike(line.RegistrationNumber, pattern, SearchPattern.Escape));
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
        var lines = await db.SignupRoster.OfCompany(tenant.Value)
            .Select(line => new SignupRosterEntry(line.Id, line.RegistrationNumber, line.Name, line.UnitId, line.SectorId, line.UserId, line.ClaimedAt))
            .ToListAsync(cancellationToken);
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenant.Value).Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(tenant.Value).Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, cancellationToken);
        var people = await db.Users.AsNoTracking().OfCompany(tenant.Value)
            .Select(user => new { user.Id, user.RegistrationNumber, user.NormalizedEmployeeIdentifier }).ToListAsync(cancellationToken);
        return new SignupRosterBook(
            lines.ToDictionary(line => line.Registration, StringComparer.Ordinal),
            units,
            sectors,
            people.Where(user => user.RegistrationNumber != null).GroupBy(user => user.RegistrationNumber!, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.Ordinal),
            people.ToDictionary(user => user.NormalizedEmployeeIdentifier, user => user.Id, StringComparer.Ordinal));
    }

    public async Task<bool> ApplyAsync(TenantId tenant, SignupRosterChanges changes, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var changed = changes.Changed.ToDictionary(entry => entry.Id);
        var ids = changed.Keys.ToArray();
        var rows = ids.Length == 0 ? [] : await db.SignupRoster.OfCompany(tenant.Value).Where(line => ids.Contains(line.Id)).ToListAsync(cancellationToken);
        // a line someone took out meanwhile: this sheet was read against a list that is no longer that one
        if (rows.Count != changed.Count) return false;
        foreach (var row in rows)
        {
            var entry = changed[row.Id];
            (row.Name, row.UnitId, row.SectorId) = (entry.Name, entry.UnitId, entry.SectorId);
        }

        db.SignupRoster.AddRange(changes.Added.Select(entry => new SignupRosterEntity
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
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.IsUniqueViolation())
        {
            // someone else was saving the list (any other failure goes up to the log)
            return false;
        }
    }

    public async Task<bool> RemoveLineAsync(TenantId tenant, Guid lineId, CancellationToken cancellationToken) =>
        await db.SignupRoster.OfCompany(tenant.Value).Where(line => line.Id == lineId).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<int> ClearAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.SignupRoster.OfCompany(tenant.Value).ExecuteDeleteAsync(cancellationToken);
}
