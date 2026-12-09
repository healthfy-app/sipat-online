using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>A line as the HR wrote it. <c>Row</c> is its number in the sheet, to say which one was refused.</summary>
public sealed record SignupRosterRow(int Row, string? Name, string? Registration, string? Unit, string? Sector);

public sealed record SignupRosterRequest(bool DryRun, IReadOnlyList<SignupRosterRow>? Rows);

public sealed record SignupRosterRefusal(int Row, string Message);

/// <summary><c>AlreadyIn</c>: lines of people who already have access; they are kept, marked as used.</summary>
public sealed record SignupRosterResult(int Added, int Updated, int Unchanged, int AlreadyIn, IReadOnlyList<SignupRosterRefusal> Refused);

public sealed record SignupRosterLine(Guid Id, string Name, string Registration, string? Unit, string? Sector, DateTimeOffset? ClaimedAt);

public sealed record SignupRosterPage(IReadOnlyList<SignupRosterLine> Items, int Total, int Claimed);

/// <summary>
/// The HR list: the people who are in at once when they sign up, without waiting for anyone. It is the company's word
/// about who works there, so its spelling of the name, its unit and its sector are the ones that count.
/// </summary>
public sealed class SignupRosterService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, CompanyPeople managers, IAuditTrail audit, TimeProvider clock)
{
    public const int MaximumRows = 2000;
    public const int MaximumLines = 20_000;
    private const int PageSize = 100;

    public async Task<Result<SignupRosterPage>> ListAsync(string? search, bool missingOnly, int offset, CancellationToken token)
    {
        var guard = await managers.AdministratorAsync(token);
        if (!guard.IsSuccess) return Result<SignupRosterPage>.Failure(guard.Error);
        var lines = db.SignupRoster.AsNoTracking().Where(line => line.TenantId == guard.Value.Tenant);
        var total = await lines.CountAsync(token);
        var claimed = await lines.CountAsync(line => line.UserId != null, token);
        if (missingOnly) lines = lines.Where(line => line.UserId == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            lines = lines.Where(line => line.Name.ToLower().Contains(term) || line.RegistrationNumber.ToLower().Contains(term));
        }

        var items = await lines.OrderBy(line => line.Name).ThenBy(line => line.Id).Skip(Math.Max(0, offset)).Take(PageSize)
            .Select(line => new SignupRosterLine(line.Id, line.Name, line.RegistrationNumber,
                db.CompanyUnits.Where(unit => unit.Id == line.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                db.CompanySectors.Where(sector => sector.Id == line.SectorId).Select(sector => sector.Name).FirstOrDefault(), line.ClaimedAt))
            .ToListAsync(token);
        return Result<SignupRosterPage>.Success(new SignupRosterPage(items, total, claimed));
    }

    /// <summary>
    /// Adds the sheet to the list: a registration that is there is updated, a new one is added, nobody is taken out. A
    /// unit or a sector the company does not have refuses its line: the list does not invent places.
    /// </summary>
    public async Task<Result<SignupRosterResult>> AddAsync(SignupRosterRequest request, CancellationToken token)
    {
        var guard = await managers.AdministratorAsync(token);
        if (!guard.IsSuccess) return Result<SignupRosterResult>.Failure(guard.Error);
        var tenant = guard.Value.Tenant;
        var rows = request.Rows ?? [];
        if (rows.Count > MaximumRows) return Failure("signup.roster.too_many", $"Envie até {MaximumRows} linhas por vez.");

        var known = await db.SignupRoster.Where(line => line.TenantId == tenant).ToDictionaryAsync(line => line.RegistrationNumber, StringComparer.Ordinal, token);
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == tenant && item.IsActive).ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, token);
        var sectors = await db.CompanySectors.AsNoTracking().Where(item => item.TenantId == tenant && item.IsActive).ToDictionaryAsync(item => item.NameKey, item => item.Id, StringComparer.Ordinal, token);
        var people = (await db.Users.AsNoTracking().Where(user => user.TenantId == tenant)
            .Select(user => new { user.Id, user.RegistrationNumber, user.NormalizedEmployeeIdentifier }).ToListAsync(token));
        var byRegistration = people.Where(user => user.RegistrationNumber != null).GroupBy(user => user.RegistrationNumber!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.Ordinal);
        var byLogin = people.ToDictionary(user => user.NormalizedEmployeeIdentifier, user => user.Id, StringComparer.Ordinal);

        int added = 0, updated = 0, unchanged = 0, alreadyIn = 0;
        var refused = new List<SignupRosterRefusal>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var now = clock.GetUtcNow();
        foreach (var row in rows)
        {
            if (ProfileText.RegistrationNumber(row.Registration) is not { IsSuccess: true, Value.Value: { } number })
            {
                refused.Add(new SignupRosterRefusal(row.Row, ProfileText.IsScientificNotation(row.Registration) ? ProfileText.ScientificNotationMessage : "Falta a matrícula, ou ela não é válida."));
                continue;
            }

            if (SignupName.Clean(row.Name) is not { } name)
            {
                refused.Add(new SignupRosterRefusal(row.Row, "Falta o nome completo, ou ele tem caracteres que não são letras."));
                continue;
            }

            if (!seen.Add(number))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"Matrícula repetida na planilha: {number}."));
                continue;
            }

            if (!TryPlace(units, row.Unit, out var unitId))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"A unidade “{row.Unit!.Trim()}” não está cadastrada na empresa."));
                continue;
            }

            if (!TryPlace(sectors, row.Sector, out var sectorId))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"O setor “{row.Sector!.Trim()}” não está cadastrado na empresa."));
                continue;
            }

            if (known.TryGetValue(number, out var line))
            {
                // a blank cell never erases what is there
                var changed = line.Name != name || (unitId is not null && line.UnitId != unitId) || (sectorId is not null && line.SectorId != sectorId);
                line.Name = name;
                line.UnitId = unitId ?? line.UnitId;
                line.SectorId = sectorId ?? line.SectorId;
                if (changed) updated++;
                else unchanged++;
                continue;
            }

            if (known.Count + 1 > MaximumLines) return Failure("signup.roster.full", $"A lista aceita até {MaximumLines:N0} pessoas.");
            var owner = byRegistration.TryGetValue(number, out var registered) ? registered
                : byLogin.TryGetValue(LoginIdentifier.Create(number).Value.NormalizedValue, out var account) ? account : (Guid?)null;
            line = new SignupRosterEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenant,
                RegistrationNumber = number,
                Name = name,
                UnitId = unitId,
                SectorId = sectorId,
                CreatedAt = now,
                UserId = owner,
                ClaimedAt = owner is null ? null : now
            };
            known[number] = line;
            db.SignupRoster.Add(line);
            if (owner is null) added++;
            else alreadyIn++;
        }

        var result = new SignupRosterResult(added, updated, unchanged, alreadyIn, refused);
        if (request.DryRun)
        {
            db.ChangeTracker.Clear();
            return Result<SignupRosterResult>.Success(result);
        }

        if (added + updated + alreadyIn > 0)
        {
            await WriteAsync("signup.roster.changed", $"added={added};updated={updated}", token);
            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException)
            {
                // someone else was saving the list: nothing of this one stays
                db.ChangeTracker.Clear();
                return Failure("signup.roster.failed", "Não foi possível gravar a lista. Nada foi alterado; tente de novo.");
            }
        }

        return Result<SignupRosterResult>.Success(result);
    }

    public async Task<Result<bool>> RemoveAsync(Guid id, CancellationToken token)
    {
        var guard = await managers.AdministratorAsync(token);
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        var line = await db.SignupRoster.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == guard.Value.Tenant, token);
        if (line is null) return Result<bool>.Failure(new DomainError("signup.roster.not_found", "Essa linha não está mais na lista."));
        db.SignupRoster.Remove(line);
        await WriteAsync("signup.roster.line_removed", id.ToString("D"), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    /// <summary>Empties the list. Who already got in by it stays.</summary>
    public async Task<Result<int>> ClearAsync(CancellationToken token)
    {
        var guard = await managers.AdministratorAsync(token);
        if (!guard.IsSuccess) return Result<int>.Failure(guard.Error);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var removed = await db.SignupRoster.Where(line => line.TenantId == guard.Value.Tenant).ExecuteDeleteAsync(token);
        await WriteAsync("signup.roster.cleared", $"removed={removed}", token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<int>.Success(removed);
    }

    private static bool TryPlace(Dictionary<string, Guid> places, string? name, out Guid? id)
    {
        id = null;
        if (string.IsNullOrWhiteSpace(name)) return true;
        if (!places.TryGetValue(ProfileText.CatalogKey(name), out var found)) return false;
        id = found;
        return true;
    }

    private Task WriteAsync(string action, string subject, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "signup_roster", subject, clock.GetUtcNow()), token);

    private static Result<SignupRosterResult> Failure(string code, string message) => Result<SignupRosterResult>.Failure(new DomainError(code, message));
}

/// <summary>What the signup does not keep past its time: forgotten requests, and the receipts of the ones decided.</summary>
public static class SignupRetention
{
    public static readonly TimeSpan PendingKept = TimeSpan.FromDays(60);
    public static readonly TimeSpan RefusedKept = TimeSpan.FromDays(30);

    public static async Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var forgotten = now - PendingKept;
        var refused = now - RefusedKept;
        return await db.SignupRequests.Where(item =>
            (item.Status == SignupStatus.Pending && item.CreatedAt < forgotten) ||
            (item.Status == SignupStatus.Refused && item.DecidedAt < refused)).ExecuteDeleteAsync(token);
    }
}
