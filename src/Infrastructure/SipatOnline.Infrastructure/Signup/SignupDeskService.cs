using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>
/// Someone waiting, as who decides sees them. <c>Alerts</c> is what does not match what the company knows:
/// <c>off_list</c> (there is a list and the registration is not on it), <c>other_name</c> (it is on the list under another
/// name), <c>claimed</c> (its line was already used), <c>taken</c> (a collaborator already has this login), <c>same_name</c>
/// (a collaborator has this very name). <c>AtLogin</c>: asked at the login page, without a key.
/// </summary>
public sealed record SignupWaiting(Guid Id, string Name, string? Registration, string? Email, string? Phone, Guid? UnitId, string? Unit, Guid? SectorId, string? Sector,
    string Login, string Link, DateTimeOffset CreatedAt, string? Picture, IReadOnlyList<string> Alerts, string? ListName, bool AtLogin);

/// <summary>
/// <c>Clean</c>: how many of all that match are on the HR list as they said, the ones "approve all" takes. Without a list
/// (<c>Listed</c>) there is nothing to check anyone against, and each one is looked at.
/// </summary>
public sealed record SignupQueue(IReadOnlyList<SignupWaiting> Items, int Total, int Clean, bool Listed);

/// <summary>How many wait and when the last one came: when this changes, the screens of the company read everything again.</summary>
public sealed record SignupPulse(int Waiting, DateTimeOffset? Latest);

public sealed record SignupDecision(IReadOnlyList<Guid>? Ids, bool WithoutPicture = false);

/// <summary>Who could not be let in, and why (the registration went to someone else meanwhile).</summary>
public sealed record SignupLeftOut(Guid Id, string Name, string Reason);

public sealed record SignupOutcome(int Done, IReadOnlyList<SignupLeftOut> Left);

public sealed record SignupCorrection(string? Name, string? Registration, Guid? UnitId, Guid? SectorId);

/// <summary>
/// The people waiting to be let in, for the administration of the company (or the operation inside it) to decide. A
/// coordinator decides about who said they are of their units; who is of none of them, or said none, they never see.
/// </summary>
public sealed class SignupDeskService(
    PlatformDbContext db,
    ITenantContext tenantContext,
    ICurrentActor actor,
    CompanyPeople managers,
    ICompanyReach companyReach,
    SignupAccounts accounts,
    LearningDistributionService distribution,
    IAuditTrail audit,
    TimeProvider clock)
{
    public const int PageSize = 60;
    public const int MaximumDecisions = 100;

    public async Task<Result<SignupPulse>> WaitingAsync(CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<SignupPulse>.Failure(guard.Error);
        var waiting = await Pending(guard.Value, PeopleScope.Everyone)
            .GroupBy(_ => 1).Select(group => new { Count = group.Count(), Latest = group.Max(item => item.CreatedAt) }).SingleOrDefaultAsync(token);
        return Result<SignupPulse>.Success(new SignupPulse(waiting?.Count ?? 0, waiting?.Latest));
    }

    public async Task<Result<SignupQueue>> ListAsync(PeopleScope scope, Guid? linkId, string? search, int offset, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<SignupQueue>.Failure(guard.Error);
        var (tenant, reach, _) = guard.Value;
        var query = Pending(guard.Value, scope);
        if (linkId is not null) query = query.Where(item => item.LinkId == linkId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = ProfileText.CatalogKey(search);
            query = query.Where(item => item.NameKey.Contains(term) || (item.RegistrationNumber != null && item.RegistrationNumber.Contains(term)));
        }

        // the pictures stay out of the list: each is asked for by its own address. What tells an alert is read for all of them
        var all = await query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.NameKey,
                item.RegistrationNumber,
                item.Email,
                item.Phone,
                item.UnitId,
                item.SectorId,
                item.Login,
                item.NormalizedLogin,
                item.LoginGenerated,
                item.LinkId,
                item.LinkName,
                item.CreatedAt,
                item.PictureVersion
            }).ToListAsync(token);
        var listed = await db.SignupRoster.AnyAsync(line => line.TenantId == tenant, token);
        var alerts = await AlertsAsync(tenant, reach, listed,
            all.Select(item => new Asking(item.Id, item.Name, item.NameKey, item.RegistrationNumber, item.LoginGenerated ? null : item.NormalizedLogin)).ToArray(), token);
        var door = await db.SignupLinks.AsNoTracking().Where(item => item.TenantId == tenant && item.AtLogin).Select(item => (Guid?)item.Id).SingleOrDefaultAsync(token);
        var page = all.Skip(Math.Max(0, offset)).Take(PageSize).ToArray();
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == tenant).ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var sectors = await db.CompanySectors.AsNoTracking().Where(item => item.TenantId == tenant).ToDictionaryAsync(item => item.Id, item => item.Name, token);
        return Result<SignupQueue>.Success(new SignupQueue(page.Select(item => new SignupWaiting(item.Id, item.Name, item.RegistrationNumber, item.Email, item.Phone,
                item.UnitId, item.UnitId is { } unit ? units.GetValueOrDefault(unit) : null, item.SectorId, item.SectorId is { } sector ? sectors.GetValueOrDefault(sector) : null,
                item.Login, item.LinkName, item.CreatedAt, item.PictureVersion is null ? null : $"/api/signup/pictures/{item.Id:D}?v={item.PictureVersion}",
                alerts[item.Id].Alerts, alerts[item.Id].ListName, item.LinkId is not null && item.LinkId == door)).ToArray(),
            all.Count, listed ? all.Count(item => alerts[item.Id].Alerts.Count == 0) : 0, listed));
    }

    /// <summary>Everyone waiting who is on the HR list as they said, for "approve all": the ids, in the order they came. Nobody without a list.</summary>
    public async Task<Result<IReadOnlyList<Guid>>> CleanIdsAsync(PeopleScope scope, Guid? linkId, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<IReadOnlyList<Guid>>.Failure(guard.Error);
        var (tenant, reach, _) = guard.Value;
        if (!await db.SignupRoster.AnyAsync(line => line.TenantId == tenant, token)) return Result<IReadOnlyList<Guid>>.Success([]);
        var query = Pending(guard.Value, scope);
        if (linkId is not null) query = query.Where(item => item.LinkId == linkId);
        var all = await query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
            .Select(item => new Asking(item.Id, item.Name, item.NameKey, item.RegistrationNumber, item.LoginGenerated ? null : item.NormalizedLogin)).ToListAsync(token);
        var alerts = await AlertsAsync(tenant, reach, true, all, token);
        return Result<IReadOnlyList<Guid>>.Success(all.Where(item => alerts[item.Id].Alerts.Count == 0).Select(item => item.Id).ToArray());
    }

    /// <summary>Who waits, of the units asked for, that is theirs to decide about.</summary>
    private IQueryable<SignupRequestEntity> Pending(CompanyManager manager, PeopleScope asked) =>
        Within(db.SignupRequests.Where(item => item.TenantId == manager.Tenant && item.Status == SignupStatus.Pending), manager.Reach.Narrow(asked));

    /// <summary>The requests of who said they are of the units of the scope (or of none).</summary>
    internal static IQueryable<SignupRequestEntity> Within(IQueryable<SignupRequestEntity> requests, PeopleScope scope)
    {
        if (scope.OnlyUnplaced) return requests.Where(item => item.UnitId == null);
        if (scope.Units is null) return requests;
        var units = scope.Units.ToArray();
        return requests.Where(item => item.UnitId != null && units.Contains(item.UnitId.Value));
    }

    /// <summary>
    /// The picture of someone waiting, only for who decides about them. The operation, which works in every company, reads
    /// it by the request alone: an image cannot say which company it is of.
    /// </summary>
    public async Task<byte[]?> PictureAsync(Guid id, CancellationToken token)
    {
        var reach = await companyReach.CurrentAsync(token);
        var operation = reach.Level == CompanyLevel.Operation;
        var tenant = tenantContext.CurrentTenantId?.Value;
        if (!reach.Manages || (!operation && tenant is null)) return null;
        return await Within(db.SignupRequests.AsNoTracking()
            .Where(item => item.Id == id && item.Status == SignupStatus.Pending && (operation || item.TenantId == tenant)), reach.Narrow(PeopleScope.Everyone))
            .Select(item => item.Picture).SingleOrDefaultAsync(token);
    }

    /// <summary>
    /// Lets people in: each becomes a participant with the password they chose. Who cannot (the registration went to
    /// someone else meanwhile) stays waiting, with the reason.
    /// </summary>
    public async Task<Result<SignupOutcome>> ApproveAsync(SignupDecision decision, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Failure(guard.Error.Code, guard.Error.Message);
        var (tenant, reach, _) = guard.Value;
        var ids = (decision.Ids ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumDecisions) return Failure("signup.too_many_ids", $"Escolha de 1 a {MaximumDecisions} pessoas por vez.");

        var entered = new List<Guid>();
        var left = new List<SignupLeftOut>();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            // two administrators deciding about the same person at the same moment: the second waits here and finds it decided
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT 1 FROM signup."SignupRequests" WHERE "TenantId" = {tenant} AND "Id" = ANY({ids}) ORDER BY "Id" FOR UPDATE""", token);
            var waiting = await Pending(guard.Value, PeopleScope.Everyone).Where(item => ids.Contains(item.Id))
                .OrderBy(item => item.CreatedAt).ToListAsync(token);
            if (waiting.Count > 0 && await PeopleLimit.CheckAsync(db, tenant, waiting.Count, token, told: reach.WholeCompany) is { } full) return Failure(full.Code, full.Message);

            var now = clock.GetUtcNow();
            var role = await accounts.ParticipantRoleAsync(token);
            var logins = waiting.Select(item => item.NormalizedLogin).ToArray();
            var registrations = waiting.Select(item => item.RegistrationNumber).OfType<string>().ToArray();
            var takenLogins = (await db.Users.Where(user => user.TenantId == tenant && logins.Contains(user.NormalizedEmployeeIdentifier))
                .Select(user => user.NormalizedEmployeeIdentifier).ToListAsync(token)).ToHashSet(StringComparer.Ordinal);
            var takenRegistrations = (await db.Users.Where(user => user.TenantId == tenant && user.RegistrationNumber != null && registrations.Contains(user.RegistrationNumber))
                .Select(user => user.RegistrationNumber!).ToListAsync(token)).ToHashSet(StringComparer.Ordinal);
            var decidedBy = Guid.TryParse(actor.UserId, out var by) ? by : (Guid?)null;
            foreach (var request in waiting)
            {
                if (request.RegistrationNumber is { } number && takenRegistrations.Contains(number) || (takenLogins.Contains(request.NormalizedLogin) && !request.LoginGenerated))
                {
                    left.Add(new SignupLeftOut(request.Id, request.Name, "A matrícula já é de outro colaborador. Corrija antes de liberar."));
                    continue;
                }

                // a login made from the name gives way to whoever took it meanwhile: the person's own screen shows the new one
                var login = request.LoginGenerated && takenLogins.Contains(request.NormalizedLogin)
                    ? await accounts.FreeLoginAsync(tenant, request.Name, token) : LoginIdentifier.Create(request.Login).Value;
                var account = accounts.Add(tenant, role, login, request.Name, request.PasswordHash!, now, request.RegistrationNumber, request.Email, request.Phone, request.UnitId, request.SectorId);
                if (!decision.WithoutPicture && request.Picture is { } picture) accounts.AddPicture(account, picture, request.PictureVersion ?? SignupAccounts.PictureVersion(picture), now);
                takenLogins.Add(login.NormalizedValue);
                if (request.RegistrationNumber is { } registration)
                {
                    takenRegistrations.Add(registration);
                    await db.SignupRoster.Where(line => line.TenantId == tenant && line.RegistrationNumber == registration && line.UserId == null)
                        .ExecuteUpdateAsync(set => set.SetProperty(line => line.UserId, account.Id).SetProperty(line => line.ClaimedAt, now), token);
                }

                Forget(request);
                request.Status = SignupStatus.Approved;
                request.DecidedAt = now;
                request.DecidedBy = decidedBy;
                request.UserId = account.Id;
                await WriteAsync("signup.request.approved", request.Id, token);
                entered.Add(account.Id);
            }

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // someone saved the same login at the same time (the HR sheet): nothing of this stays
            db.ChangeTracker.Clear();
            return Failure("signup.conflict", "Alguém cadastrou uma dessas pessoas agora mesmo. Atualize a lista e tente de novo.");
        }

        db.ChangeTracker.Clear();
        if (entered.Count > 0)
        {
            await CompanyRegistryService.LinkPlacedAsync(db, tenant, token);
            // people who arrive while a training is live start with its days already there
            await distribution.EnsureAssignmentsAsync(tenant, entered, token);
        }

        return Result<SignupOutcome>.Success(new SignupOutcome(entered.Count, left));
    }

    /// <summary>Refuses: what the person sent is deleted at once, and the place goes back to the link.</summary>
    public async Task<Result<SignupOutcome>> RefuseAsync(SignupDecision decision, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Failure(guard.Error.Code, guard.Error.Message);
        var tenant = guard.Value.Tenant;
        var ids = (decision.Ids ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumDecisions) return Failure("signup.too_many_ids", $"Escolha de 1 a {MaximumDecisions} pessoas por vez.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM signup."SignupRequests" WHERE "TenantId" = {tenant} AND "Id" = ANY({ids}) ORDER BY "Id" FOR UPDATE""", token);
        var waiting = await Pending(guard.Value, PeopleScope.Everyone).Where(item => ids.Contains(item.Id)).ToListAsync(token);
        var now = clock.GetUtcNow();
        foreach (var request in waiting)
        {
            Forget(request);
            request.Status = SignupStatus.Refused;
            request.DecidedAt = now;
            request.DecidedBy = Guid.TryParse(actor.UserId, out var by) ? by : null;
            await WriteAsync("signup.request.refused", request.Id, token);
        }

        foreach (var group in waiting.Where(item => item.LinkId != null).GroupBy(item => item.LinkId!.Value).OrderBy(group => group.Key))
        {
            var count = group.Count();
            await db.SignupLinks.Where(link => link.Id == group.Key)
                .ExecuteUpdateAsync(set => set.SetProperty(link => link.UsedCount, link => link.UsedCount > count ? link.UsedCount - count : 0), token);
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<SignupOutcome>.Success(new SignupOutcome(waiting.Count, []));
    }

    /// <summary>"Não é da minha unidade": who waits is of no unit, and only the administration still sees them.</summary>
    public async Task<Result<SignupOutcome>> NotMineAsync(SignupDecision decision, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Failure(guard.Error.Code, guard.Error.Message);
        var ids = (decision.Ids ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumDecisions) return Failure("signup.too_many_ids", $"Escolha de 1 a {MaximumDecisions} pessoas por vez.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM signup."SignupRequests" WHERE "TenantId" = {guard.Value.Tenant} AND "Id" = ANY({ids}) ORDER BY "Id" FOR UPDATE""", token);
        var waiting = await Pending(guard.Value, PeopleScope.Everyone).Where(item => ids.Contains(item.Id) && item.UnitId != null).ToListAsync(token);
        foreach (var request in waiting)
        {
            request.UnitId = null;
            request.SectorId = null;
            await WriteAsync("signup.request.not_of_unit", request.Id, token);
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<SignupOutcome>.Success(new SignupOutcome(waiting.Count, []));
    }

    /// <summary>Someone typed their registration or name wrong: corrected before letting them in. The login follows the registration.</summary>
    public async Task<Result<bool>> CorrectAsync(Guid id, SignupCorrection correction, CancellationToken token)
    {
        static Result<bool> Wrong(string field, string message) => Result<bool>.Failure(new DomainError($"signup.{field}.invalid", message));
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<bool>.Failure(guard.Error);
        var (tenant, reach, _) = guard.Value;
        var request = await Pending(guard.Value, PeopleScope.Everyone).SingleOrDefaultAsync(item => item.Id == id, token);
        if (request is null) return Result<bool>.Failure(new DomainError("signup.request.not_found", "Esse pedido já foi decidido."));
        if (SignupName.Clean(correction.Name) is not { } name) return Wrong("name", "Escreva o nome completo, só com letras.");
        var number = ProfileText.RegistrationNumber(correction.Registration);
        if (!number.IsSuccess) return Wrong("registration", number.Error.Message);
        if (!reach.Covers(correction.UnitId)) return Wrong("unit", "Escolha uma unidade que você coordena.");
        if (correction.UnitId is { } unit && unit != request.UnitId && !await db.CompanyUnits.AnyAsync(item => item.Id == unit && item.TenantId == tenant && item.IsActive, token))
            return Wrong("unit", "A unidade não está na lista da empresa.");
        if (correction.SectorId is { } sector && sector != request.SectorId && !await db.CompanySectors.AnyAsync(item => item.Id == sector && item.TenantId == tenant && item.IsActive &&
            (reach.WholeCompany || db.CompanyUnitSectors.Any(link => link.UnitId == correction.UnitId && link.SectorId == sector)), token))
            return Wrong("sector", reach.WholeCompany ? "O setor não está na lista da empresa." : "O setor não é desta unidade.");

        if (number.Value.Value != request.RegistrationNumber)
        {
            if (number.Value.Value is { } changed)
            {
                var login = LoginIdentifier.Create(changed);
                if (!login.IsSuccess) return Wrong("registration", login.Error.Message);
                if (await db.Users.AnyAsync(user => user.TenantId == tenant && (user.NormalizedEmployeeIdentifier == login.Value.NormalizedValue || user.RegistrationNumber == changed), token) ||
                    await db.SignupRequests.AnyAsync(item => item.TenantId == tenant && item.Id != id && item.Status == SignupStatus.Pending && item.NormalizedLogin == login.Value.NormalizedValue, token))
                    return Wrong("registration", "Essa matrícula já é de outra pessoa.");
                (request.Login, request.NormalizedLogin, request.LoginGenerated) = (login.Value.Value, login.Value.NormalizedValue, false);
            }
            else
            {
                var login = await accounts.FreeLoginAsync(tenant, name, token);
                (request.Login, request.NormalizedLogin, request.LoginGenerated) = (login.Value, login.NormalizedValue, true);
            }

            request.RegistrationNumber = number.Value.Value;
        }

        request.Name = name;
        request.NameKey = ProfileText.CatalogKey(name);
        request.UnitId = correction.UnitId;
        request.SectorId = correction.SectorId;
        await WriteAsync("signup.request.corrected", id, token);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return Wrong("registration", "Essa matrícula já é de outra pessoa.");
        }

        return Result<bool>.Success(true);
    }

    /// <summary>Takes what identifies the person out of the request.</summary>
    internal static void Forget(SignupRequestEntity request)
    {
        request.Name = string.Empty;
        request.NameKey = string.Empty;
        request.RegistrationNumber = null;
        request.Email = null;
        request.Phone = null;
        request.UnitId = null;
        request.SectorId = null;
        request.Login = string.Empty;
        request.NormalizedLogin = string.Empty;
        request.PasswordHash = null;
        request.Picture = null;
        request.PictureVersion = null;
    }

    /// <summary>Someone waiting, as they are checked against what the company knows. <c>Login</c> is null when it was made from the name: it gives way to whoever has it.</summary>
    private sealed record Asking(Guid Id, string Name, string NameKey, string? Registration, string? Login);

    /// <remarks>To a coordinator an alert tells about nobody outside their units: not who has the name, nor the name the HR list has.</remarks>
    private async Task<IReadOnlyDictionary<Guid, (IReadOnlyList<string> Alerts, string? ListName)>> AlertsAsync(Guid tenant, CompanyReach reach, bool hasList,
        IReadOnlyCollection<Asking> people, CancellationToken token)
    {
        var known = new Dictionary<Guid, (IReadOnlyList<string>, string?)>();
        if (people.Count == 0) return known;
        var users = await db.Users.AsNoTracking().Where(user => user.TenantId == tenant)
            .Select(user => new { user.DisplayName, user.NormalizedEmployeeIdentifier, user.RegistrationNumber, user.UnitId }).ToListAsync(token);
        var participants = users.Where(user => reach.Covers(user.UnitId)).Select(user => ProfileText.CatalogKey(user.DisplayName)).ToHashSet(StringComparer.Ordinal);
        var logins = users.Select(user => user.NormalizedEmployeeIdentifier).ToHashSet(StringComparer.Ordinal);
        var taken = users.Select(user => user.RegistrationNumber).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var registrations = people.Select(item => item.Registration).OfType<string>().ToArray();
        var lines = hasList
            ? await db.SignupRoster.AsNoTracking().Where(line => line.TenantId == tenant && registrations.Contains(line.RegistrationNumber))
                .ToDictionaryAsync(line => line.RegistrationNumber, StringComparer.Ordinal, token)
            : [];
        foreach (var (id, name, nameKey, registration, login) in people)
        {
            var alerts = new List<string>();
            var line = registration is null ? null : lines.GetValueOrDefault(registration);
            // a line that was used says it all: whoever used it has the login
            var used = line is { UserId: not null };
            if (!used && ((login is not null && logins.Contains(login)) || (registration is not null && taken.Contains(registration)))) alerts.Add("taken");
            if (hasList && line is null) alerts.Add("off_list");
            else if (used) alerts.Add("claimed");
            else if (line is not null && !SignupName.IsSame(name, line.Name)) alerts.Add("other_name");
            if (participants.Contains(nameKey)) alerts.Add("same_name");
            known[id] = (alerts, reach.WholeCompany && line is not null && !SignupName.IsSame(name, line.Name) ? line.Name : null);
        }

        return known;
    }

    private Task WriteAsync(string action, Guid request, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "signup_request", request.ToString("D"), clock.GetUtcNow()), token);

    private static Result<SignupOutcome> Failure(string code, string message) => Result<SignupOutcome>.Failure(new DomainError(code, message));
}
