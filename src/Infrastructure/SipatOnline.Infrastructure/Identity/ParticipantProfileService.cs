using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Infrastructure.Identity;

/// <summary><c>Moved</c>: after the unit of someone who coordinates others was changed, what they coordinate.</summary>
public sealed record ParticipantProfile(Guid Id, string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId, MovedCoordinator? Moved = null);

/// <summary>The form of one participant: every field is replaced, so an empty one clears. Unit and sector must be active ones of the company, unless the person already has it.</summary>
public sealed record ChangeProfileRequest(string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId);

/// <summary><c>Field</c> is "unit" or "sector"; a null <c>ValueId</c> takes the unit or sector off.</summary>
public sealed record ChangePlacementRequest(IReadOnlyList<Guid>? UserIds, string? Field, Guid? ValueId);

/// <summary>Someone who changed unit and coordinates some: the coordination does not change by itself, and the screen asks.</summary>
public sealed record MovedCoordinator(Guid Id, string Name, Guid? UnitId, string? UnitName, IReadOnlyList<CoordinatedUnit> Coordinates);

/// <summary>How many people moved, and what that did to their trainings: days given, untouched days taken back, trainings received.</summary>
public sealed record PlacementResult(int Changed, int Added, int Removed, IReadOnlyList<string> ReceivedTrainings, IReadOnlyList<MovedCoordinator>? Coordinators = null);

/// <summary>The registration, contact, unit and sector of the people of a company, one at a time or many at once. Who may change whose is <see cref="CompanyReach.Over"/>.</summary>
public sealed class ParticipantProfileService(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users,
    CompanyPeople people,
    ICompanyReach companyReach,
    ITenantContext tenantContext,
    ICurrentActor actor,
    IAuditTrail audit,
    SipatOnline.Infrastructure.Learning.LearningDistributionService distribution,
    TimeProvider clock)
{
    public const int MaximumPlacementIds = 2000;
    private const int MaximumEmailLength = 256;

    /// <summary>The profiles of the participants of the company, or of the units (or of who has none) asked for.</summary>
    public async Task<Result<IReadOnlyList<ParticipantProfile>>> ListAsync(PeopleScope scope, CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant)
            return Failure<IReadOnlyList<ParticipantProfile>>("tenant.context.required", "Não foi possível identificar a empresa.");

        var reach = await companyReach.CurrentAsync(token);
        if (!reach.Manages) return Failure<IReadOnlyList<ParticipantProfile>>("identity.forbidden", "Você não tem permissão para consultar participantes.");
        var list = await db.People(tenant.Value).AsNoTracking().Within(reach.Narrow(scope))
            .Select(user => new ParticipantProfile(user.Id, user.RegistrationNumber, user.Email, user.Phone, user.UnitId, user.SectorId, null))
            .ToListAsync(token);
        return Result<IReadOnlyList<ParticipantProfile>>.Success(list);
    }

    public async Task<Result<ParticipantProfile>> ChangeAsync(Guid userId, ChangeProfileRequest request, CancellationToken token)
    {
        var found = await people.FindAsync(userId, AccountPower.Record, token);
        if (!found.IsSuccess) return Result<ParticipantProfile>.Failure(found.Error);
        var user = found.Value;
        var tenant = user.TenantId!.Value;
        var reach = await companyReach.CurrentAsync(token);

        var registration = ProfileText.RegistrationNumber(request.RegistrationNumber);
        if (!registration.IsSuccess) return Result<ParticipantProfile>.Failure(registration.Error);
        var phone = ProfileText.Phone(request.Phone);
        if (!phone.IsSuccess) return Result<ParticipantProfile>.Failure(phone.Error);
        var email = ProfileText.Email(request.Email);
        if (!email.IsSuccess) return Result<ParticipantProfile>.Failure(email.Error);
        if (email.Value.Value is { Length: > MaximumEmailLength })
            return Failure<ParticipantProfile>("profile.email.invalid", "O e-mail informado não é válido.");

        if (registration.Value.Value is { } number &&
            await db.People(tenant).AnyAsync(other => other.Id != user.Id && other.RegistrationNumber == number, token))
            return Failure<ParticipantProfile>("profile.registration.duplicate", reach.WholeCompany ? "A matrícula pertence a outro colaborador." : TakenMessage);

        // a coordinator moves people only among their own units, and only to the sectors those have
        if (!reach.Covers(request.UnitId)) return Failure<ParticipantProfile>("profile.unit.invalid", "Escolha uma das suas unidades.");
        if (request.UnitId is { } unitId && unitId != user.UnitId &&
            !await db.CompanyUnits.AnyAsync(item => item.Id == unitId && item.TenantId == tenant && item.IsActive, token))
            return Failure<ParticipantProfile>("profile.unit.invalid", "A unidade não está na lista da empresa.");
        if (request.SectorId is { } sectorId && sectorId != user.SectorId && !await SectorIsOfferedAsync(tenant, reach, request.UnitId, sectorId, token))
            return Failure<ParticipantProfile>("profile.sector.invalid", "O setor não está na lista da empresa.");

        var before = new SipatOnline.Infrastructure.Learning.PlacementBefore(user.Id, user.UnitId, user.SectorId);
        user.RegistrationNumber = registration.Value.Value;
        user.Email = email.Value.Value;
        user.NormalizedEmail = email.Value.Value is null ? null : users.NormalizeEmail(email.Value.Value);
        user.Phone = phone.Value.Value;
        user.UnitId = request.UnitId;
        user.SectorId = request.SectorId;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();

        await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, "identity.user.profile_changed", "user",
            user.Id.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        // where a person is in a unit and a sector, that sector is one of that unit
        await CompanyRegistryService.LinkPlacedAsync(db, tenant, token);
        // a new unit or sector brings the trainings that are for it, and takes back the untouched ones that are not
        if (before.UnitId != user.UnitId || before.SectorId != user.SectorId)
            await distribution.PlacementChangedAsync(tenant, [before], token);
        return Result<ParticipantProfile>.Success(new ParticipantProfile(user.Id, user.RegistrationNumber, user.Email, user.Phone, user.UnitId, user.SectorId,
            before.UnitId == user.UnitId ? null : (await MovedCoordinatorsAsync(tenant, [user.Id], token)).FirstOrDefault()));
    }

    public async Task<Result<PlacementResult>> ChangePlacementAsync(ChangePlacementRequest request, CancellationToken token)
    {
        var guard = await people.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<PlacementResult>.Failure(guard.Error);
        var (tenant, reach, me) = guard.Value;

        var ids = (request.UserIds ?? []).Distinct().ToList();
        if (ids.Count > MaximumPlacementIds)
            return Failure<PlacementResult>("placement.too_many", $"Escolha no máximo {MaximumPlacementIds} pessoas por vez.");
        var isUnit = string.Equals(request.Field, "unit", StringComparison.Ordinal);
        if (!isUnit && !string.Equals(request.Field, "sector", StringComparison.Ordinal))
            return Failure<PlacementResult>("placement.field.invalid", "Escolha unidade ou setor.");

        if (isUnit && !reach.Covers(request.ValueId)) return Failure<PlacementResult>("profile.unit.invalid", "Escolha uma das suas unidades.");
        if (request.ValueId is { } valueId)
        {
            var valid = isUnit
                ? await db.CompanyUnits.AnyAsync(item => item.Id == valueId && item.TenantId == tenant && item.IsActive, token)
                : await SectorIsOfferedAsync(tenant, reach, null, valueId, token);
            if (!valid)
                return isUnit
                    ? Failure<PlacementResult>("profile.unit.invalid", "A unidade não está na lista da empresa.")
                    : Failure<PlacementResult>("profile.sector.invalid", "O setor não está na lista da empresa.");
        }

        var found = await db.People(tenant).Within(reach.Narrow(PeopleScope.Everyone)).Where(user => ids.Contains(user.Id)).ToListAsync(token);
        var levels = await CompanyLevels.OfAsync(db, tenant, ids, token);
        var moved = new List<SipatOnline.Infrastructure.Learning.PlacementBefore>();
        // who is not theirs to change stays where they are
        foreach (var user in found.Where(user => reach.Over(levels.GetValueOrDefault(user.Id), user.UnitId, user.Id == me) >= AccountPower.Record))
        {
            var before = new SipatOnline.Infrastructure.Learning.PlacementBefore(user.Id, user.UnitId, user.SectorId);
            if (isUnit)
            {
                if (user.UnitId == request.ValueId) continue;
                user.UnitId = request.ValueId;
            }
            else
            {
                if (user.SectorId == request.ValueId) continue;
                user.SectorId = request.ValueId;
            }

            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            moved.Add(before);
        }

        var changed = moved.Count;
        if (changed == 0) return Result<PlacementResult>.Success(new PlacementResult(0, 0, 0, []));

        await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, "identity.users.placement_changed", "user",
            $"{(isUnit ? "unit" : "sector")}:{changed}", clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        await CompanyRegistryService.LinkPlacedAsync(db, tenant, token);
        var sync = await distribution.PlacementChangedAsync(tenant, moved, token);
        return Result<PlacementResult>.Success(new PlacementResult(changed, sync.Added, sync.Removed, sync.ReceivedTrainings,
            isUnit ? await MovedCoordinatorsAsync(tenant, moved.Select(before => before.ParticipantId).ToArray(), token) : []));
    }

    /// <summary>The ones who changed unit and coordinate some that is not the one they are of now.</summary>
    public async Task<IReadOnlyList<MovedCoordinator>> MovedCoordinatorsAsync(Guid tenant, IReadOnlyCollection<Guid> moved, CancellationToken token)
    {
        var rows = await (from item in db.UnitCoordinators.AsNoTracking()
                          join unit in db.CompanyUnits.AsNoTracking() on item.UnitId equals unit.Id
                          join user in db.Users.AsNoTracking() on item.UserId equals user.Id
                          where item.TenantId == tenant && moved.Contains(item.UserId)
                          orderby unit.Name
                          select new { user.Id, user.DisplayName, user.UnitId, Coordinated = new CoordinatedUnit(unit.Id, unit.Name) }).ToListAsync(token);
        var names = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenant).ToDictionaryAsync(unit => unit.Id, unit => unit.Name, token);
        return rows.GroupBy(row => row.Id)
            .Where(group => group.All(row => row.Coordinated.Id != row.UnitId))
            .Select(group => new MovedCoordinator(group.Key, group.First().DisplayName, group.First().UnitId,
                group.First().UnitId is { } unit ? names.GetValueOrDefault(unit) : null, group.Select(row => row.Coordinated).ToArray())).ToArray();
    }

    /// <summary>A sector someone may be put in: of the company, or, for a coordinator, of their units.</summary>
    private Task<bool> SectorIsOfferedAsync(Guid tenant, CompanyReach reach, Guid? unitId, Guid sectorId, CancellationToken token)
    {
        var sectors = db.CompanySectors.Where(item => item.Id == sectorId && item.TenantId == tenant && item.IsActive);
        if (reach.Units is not { } reached) return sectors.AnyAsync(token);
        var units = unitId is { } unit ? [unit] : reached.ToArray();
        return sectors.AnyAsync(item => db.CompanyUnitSectors.Any(link => link.SectorId == item.Id && units.Contains(link.UnitId)), token);
    }

    /// <summary>What a coordinator reads of something that is of someone out of their reach: it is in use, and nothing else.</summary>
    internal const string TakenMessage = "Essa matrícula já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.";

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
