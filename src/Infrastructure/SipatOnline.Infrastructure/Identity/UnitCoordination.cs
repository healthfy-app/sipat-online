using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>A unit in a list of them.</summary>
public sealed record CoordinatedUnit(Guid Id, string Name);

/// <summary>Someone in the company's administration, or who coordinates a unit of it.</summary>
public sealed record TeamMember(Guid Id, string Name, string Login, bool IsActive, Guid? UnitId, string? UnitName, string? Picture);

/// <summary>A unit, how many people with access it has, and who coordinates it.</summary>
public sealed record TeamUnit(Guid Id, string Name, bool IsActive, int People, IReadOnlyList<TeamMember> Coordinators);

/// <summary>One level that was given or taken: when, by whom, whose, and of which unit. <c>What</c>: admin.given, admin.removed, unit.given, unit.removed.</summary>
public sealed record TeamEvent(DateTimeOffset At, string What, string By, string Whose, string? Unit);

/// <summary>Who takes care of the company and of each unit of it.</summary>
public sealed record CompanyTeam(IReadOnlyList<TeamMember> Administrators, IReadOnlyList<TeamUnit> Units, IReadOnlyList<TeamEvent> History, bool Appoints);

/// <summary>What someone coordinates, after it was changed.</summary>
public sealed record Coordination(Guid UserId, IReadOnlyList<CoordinatedUnit> Units);

/// <summary><c>Own</c>: each one coordinates the unit they are of; otherwise everyone coordinates these.</summary>
public sealed record DelegationRequest(IReadOnlyList<Guid>? UserIds, IReadOnlyList<Guid>? UnitIds, bool Own = false);

public sealed record Delegation(int Delegated, IReadOnlyList<KeptAccount> Kept);

/// <summary>
/// Who coordinates each unit, delegated and taken by the administration of the company (or the operation inside it). It
/// is the only thing that makes someone a coordinator: the account, the password and the progress are the same. Every unit
/// given or taken is written down, by whom and when.
/// </summary>
public sealed class UnitCoordination(PlatformDbContext db, CompanyPeople people, ICompanyReach reach, ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
{
    public const string Given = "identity.coordination.given", Removed = "identity.coordination.removed";
    public const int MaximumPeople = 2000;
    private const int HistoryLength = 100;
    private static readonly string[] Recorded = [Given, Removed, "identity.user.promoted_to_admin", "identity.user.admin_removed"];

    /// <summary>Replaces the units someone coordinates; none takes the coordination from them.</summary>
    public async Task<Result<Coordination>> SetAsync(Guid userId, IReadOnlyCollection<Guid>? unitIds, CancellationToken token)
    {
        var manager = await people.AdministratorAsync(token);
        if (!manager.IsSuccess) return Result<Coordination>.Failure(manager.Error);
        var tenant = manager.Value.Tenant;
        var person = await people.FindAsync(userId, AccountPower.See, token);
        if (!person.IsSuccess) return Result<Coordination>.Failure(person.Error);
        var wanted = (unitIds ?? []).Distinct().ToArray();
        var rows = await db.UnitCoordinators.Where(item => item.TenantId == tenant && item.UserId == userId).ToListAsync(token);
        var added = wanted.Except(rows.Select(row => row.UnitId)).ToArray();
        if (added.Length > 0 && await RefusedAsync(tenant, person.Value, token) is { } reason)
            return Failure<Coordination>("identity.coordination.refused", reason);
        // one already coordinated stays even if the unit was put away since
        if (await db.CompanyUnits.CountAsync(unit => unit.TenantId == tenant && unit.IsActive && added.Contains(unit.Id), token) != added.Length)
            return Failure<Coordination>("identity.coordination.unit", "A unidade não está na lista da empresa.");

        var gone = rows.Where(row => !wanted.Contains(row.UnitId)).ToArray();
        db.UnitCoordinators.RemoveRange(gone);
        foreach (var unit in added) Add(tenant, userId, unit, manager.Value.User);
        foreach (var unit in added) await WriteAsync(Given, tenant, userId, unit, token);
        foreach (var row in gone) await WriteAsync(Removed, tenant, userId, row.UnitId, token);
        // whoever has no unit left ends the sessions that still say they coordinate
        if (wanted.Length == 0 && rows.Count > 0) person.Value.SecurityStamp = CompanyLevels.NewStamp();
        await db.SaveChangesAsync(token);
        return Result<Coordination>.Success(new Coordination(userId, await UnitsOfAsync(tenant, userId, token)));
    }

    /// <summary>Gives units to many at once, on top of what each already coordinates. Who cannot is left out, with the reason.</summary>
    public async Task<Result<Delegation>> DelegateAsync(DelegationRequest request, CancellationToken token)
    {
        var manager = await people.AdministratorAsync(token);
        if (!manager.IsSuccess) return Result<Delegation>.Failure(manager.Error);
        var tenant = manager.Value.Tenant;
        var ids = (request.UserIds ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumPeople) return Failure<Delegation>("identity.coordination.people", $"Escolha de 1 a {MaximumPeople} pessoas.");
        var active = (await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenant && unit.IsActive).Select(unit => unit.Id).ToListAsync(token)).ToHashSet();
        var wanted = request.Own ? [] : (request.UnitIds ?? []).Distinct().ToArray();
        if (!request.Own && (wanted.Length == 0 || !wanted.All(active.Contains)))
            return Failure<Delegation>("identity.coordination.unit", "Escolha as unidades que elas vão coordenar.");

        var found = await db.People(tenant).AsNoTracking().Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.IsActive, user.UnitId }).ToListAsync(token);
        var levels = await CompanyLevels.OfAsync(db, tenant, ids, token);
        var known = (await db.UnitCoordinators.AsNoTracking().Where(item => item.TenantId == tenant && ids.Contains(item.UserId))
            .Select(item => new { item.UserId, item.UnitId }).ToListAsync(token)).Select(item => (item.UserId, item.UnitId)).ToHashSet();
        var kept = new List<KeptAccount>();
        var delegated = 0;
        foreach (var person in found)
        {
            var reason = levels.GetValueOrDefault(person.Id) == CompanyLevel.Administrator ? "Já alcança a empresa inteira."
                : !person.IsActive ? "Está sem acesso."
                : request.Own && (person.UnitId is not { } own || !active.Contains(own)) ? "Está sem unidade."
                : null;
            if (reason is not null)
            {
                kept.Add(new KeptAccount(person.Id, person.DisplayName, reason));
                continue;
            }

            delegated++;
            foreach (var unit in (request.Own ? [person.UnitId!.Value] : wanted).Where(unit => !known.Contains((person.Id, unit))))
            {
                Add(tenant, person.Id, unit, manager.Value.User);
                await WriteAsync(Given, tenant, person.Id, unit, token);
            }
        }

        await db.SaveChangesAsync(token);
        return Result<Delegation>.Success(new Delegation(delegated, kept));
    }

    /// <summary>Takes the coordination from people who lose the access or become administrators. The caller saves it with that.</summary>
    public async Task RevokeAsync(Guid tenant, IReadOnlyCollection<Guid> userIds, CancellationToken token)
    {
        var rows = await db.UnitCoordinators.Where(item => item.TenantId == tenant && userIds.Contains(item.UserId)).ToListAsync(token);
        if (rows.Count == 0) return;
        db.UnitCoordinators.RemoveRange(rows);
        foreach (var row in rows) await WriteAsync(Removed, tenant, row.UserId, row.UnitId, token);
    }

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(Guid tenant, Guid userId, CancellationToken token) => UnitsOfAsync(db, tenant, userId, token);

    internal static async Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(PlatformDbContext db, Guid tenant, Guid userId, CancellationToken token) =>
        await (from item in db.UnitCoordinators.AsNoTracking()
               join unit in db.CompanyUnits.AsNoTracking() on item.UnitId equals unit.Id
               where item.TenantId == tenant && item.UserId == userId
               orderby unit.Name
               select new CoordinatedUnit(unit.Id, unit.Name)).ToListAsync(token);

    /// <summary>The whole team, for whoever administrates the company: the administrators, each unit with its coordinators, and what was given and taken.</summary>
    public async Task<Result<CompanyTeam>> TeamAsync(CancellationToken token)
    {
        var manager = await people.AdministratorAsync(token);
        if (!manager.IsSuccess) return Result<CompanyTeam>.Failure(manager.Error);
        var tenant = manager.Value.Tenant;
        var units = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenant).OrderBy(unit => unit.Name)
            .Select(unit => new { unit.Id, unit.Name, unit.IsActive }).ToListAsync(token);
        var names = units.ToDictionary(unit => unit.Id, unit => unit.Name);
        var counts = await db.People(tenant).AsNoTracking().Where(user => user.IsActive && user.UnitId != null)
            .GroupBy(user => user.UnitId!.Value).Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var links = await db.UnitCoordinators.AsNoTracking().Where(item => item.TenantId == tenant).Select(item => new { item.UserId, item.UnitId }).ToListAsync(token);
        var coordinating = links.Select(link => link.UserId).Distinct().ToArray();
        var administrators = await db.Users.AsNoTracking().Where(user => user.TenantId == tenant).OnlyAdministrators(db).Select(user => user.Id).ToListAsync(token);
        var members = (await db.Users.AsNoTracking().Where(user => user.TenantId == tenant && (coordinating.Contains(user.Id) || administrators.Contains(user.Id)))
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.EmployeeIdentifier,
                user.IsActive,
                user.UnitId,
                Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
            }).ToListAsync(token)).ToDictionary(user => user.Id, user => new TeamMember(user.Id, user.DisplayName, user.EmployeeIdentifier, user.IsActive, user.UnitId,
                user.UnitId is { } unit ? names.GetValueOrDefault(unit) : null,
                user.Picture is null ? null : Profile.UserPictureEntity.Link(user.Id, user.Picture)));

        IReadOnlyList<TeamMember> Named(IEnumerable<Guid> ids) => ids.Where(members.ContainsKey).Select(id => members[id])
            .OrderBy(member => member.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return Result<CompanyTeam>.Success(new CompanyTeam(Named(administrators),
            // a unit put away shows while someone still coordinates it
            units.Where(unit => unit.IsActive || links.Any(link => link.UnitId == unit.Id))
                .Select(unit => new TeamUnit(unit.Id, unit.Name, unit.IsActive, counts.GetValueOrDefault(unit.Id),
                    Named(links.Where(link => link.UnitId == unit.Id).Select(link => link.UserId)))).ToArray(),
            await HistoryAsync(tenant, names, token),
            (await reach.CurrentAsync(token)).Level == CompanyLevel.Operation));
    }

    private async Task<IReadOnlyList<TeamEvent>> HistoryAsync(Guid tenant, IReadOnlyDictionary<Guid, string> units, CancellationToken token)
    {
        var rows = await db.AuditEntries.AsNoTracking().Where(item => item.TenantId == tenant && Recorded.Contains(item.Action))
            .OrderByDescending(item => item.OccurredAt).Take(HistoryLength).ToListAsync(token);
        // a coordination is written as "person:unit"
        var read = rows.Select(row =>
        {
            var parts = row.SubjectId.Split(':', 2);
            return new { row.OccurredAt, row.Action, By = Parsed(row.ActorId), Whose = Parsed(parts[0]), Unit = parts.Length > 1 ? Parsed(parts[1]) : null };
        }).ToArray();
        var ids = read.SelectMany(item => new[] { item.By, item.Whose }).OfType<Guid>().Distinct().ToArray();
        var named = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.TenantId })
            .ToDictionaryAsync(user => user.Id, user => user.TenantId is null ? Chat.ChatService.OperationName : user.DisplayName, token);
        string Name(Guid? id) => id is { } known ? named.GetValueOrDefault(known, "Conta excluída") : Chat.ChatService.OperationName;
        return read.Select(item => new TeamEvent(item.OccurredAt, item.Action switch
        {
            Given => "unit.given",
            Removed => "unit.removed",
            "identity.user.promoted_to_admin" => "admin.given",
            _ => "admin.removed"
        }, Name(item.By), Name(item.Whose), item.Unit is { } unit ? units.GetValueOrDefault(unit, "Unidade excluída") : null)).ToArray();

        static Guid? Parsed(string value) => Guid.TryParse(value, out var id) ? id : null;
    }

    /// <summary>Why someone cannot coordinate, or null.</summary>
    private async Task<string?> RefusedAsync(Guid tenant, PlatformIdentityUser person, CancellationToken token) =>
        !person.IsActive ? "Esta pessoa está sem acesso. Reative antes de delegar."
            : (await CompanyLevels.OfAsync(db, tenant, [person.Id], token)).GetValueOrDefault(person.Id) == CompanyLevel.Administrator
                ? "Um administrador já alcança a empresa inteira." : null;

    private void Add(Guid tenant, Guid user, Guid unit, Guid? by) => db.UnitCoordinators.Add(new UnitCoordinatorEntity
    {
        UserId = user,
        UnitId = unit,
        TenantId = tenant,
        CreatedAt = clock.GetUtcNow(),
        CreatedBy = by
    });

    private Task WriteAsync(string action, Guid tenant, Guid user, Guid unit, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", new TenantId(tenant), action, "user", $"{user:D}:{unit:D}", clock.GetUtcNow()), token);

    private static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));
}
