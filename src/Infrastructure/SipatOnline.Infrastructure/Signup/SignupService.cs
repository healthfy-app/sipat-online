using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Signup;

public sealed record SignupPlace(Guid Id, string Name);

public sealed record SignupUnit(Guid Id, string Name, IReadOnlyList<SignupPlace> Sectors);

/// <summary>What the page of a link shows. A fixed unit comes alone in <c>Units</c>, with its sectors when the sector is not fixed too.</summary>
public sealed record SignupOpening(string Company, SignupPlace? Unit, SignupPlace? Sector, IReadOnlyList<SignupUnit> Units,
    string Registration, string Email, string Phone, string Picture, bool RosterOnly);

/// <summary>What the login page offers: some way to sign up (<c>Available</c>), without a key (<c>Door</c>) or with the key of a link (<c>Links</c>).</summary>
public sealed record SignupAvailability(bool Door, bool Links)
{
    public bool Available => Door || Links;
}

/// <summary>The form is sent by a link's key or, without one, by the door of the login page (<c>Door</c>).</summary>
public sealed record SignupForm(string? Key, string? Receipt, string? Name, string? Registration, string? Email, string? Phone,
    Guid? UnitId, Guid? SectorId, string? Password, string? PictureBase64, bool Door = false);

/// <summary>How the request of one device stands: <c>pending</c>, <c>approved</c> or <c>refused</c>, and who it is (nothing once refused).</summary>
public sealed record SignupReceipt(string Status, string? Login = null, string? Name = null, string? Unit = null, string? Sector = null)
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Refused = "refused";
}

/// <summary>
/// The public side of the signup: anyone with a key of the company, or at its login page, opens the form and sends it.
/// That gives nothing by itself: who signs up becomes a request that waits, apart from the people, for someone of the
/// company. Only by a key, and where the company turned it on, is who is on the HR list in at once.
/// </summary>
public sealed class SignupService(
    PlatformDbContext db,
    ITenantContext tenantContext,
    SignupAccounts accounts,
    ILoginAttemptCounter attempts,
    LearningDistributionService distribution,
    IAuditTrail audit,
    IMemoryCache cache,
    TimeProvider clock,
    ILogger<SignupService> logger)
{
    /// <summary>
    /// Refusals that tell who exists (a registration taken, a name not on the list), for one address in one minute. Past
    /// them the address is not answered until the minute ends, not even when it gets one right.
    /// </summary>
    public const int RefusalsPerMinute = 30;
    private const int MaximumEmailLength = 256;
    private const string Actor = "signup";
    private static readonly TimeSpan AvailabilityKept = TimeSpan.FromSeconds(30);

    /// <summary>The company has a way to sign up now, its login page's own or a link taking people: the login page offers it.</summary>
    public async Task<SignupAvailability> AvailableAsync(CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant) return new SignupAvailability(false, false);
        return (await cache.GetOrCreateAsync(AvailabilityKey(tenant.Value), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = AvailabilityKept;
            var now = clock.GetUtcNow();
            return new SignupAvailability((await SignupDoor.ReadAsync(db, tenant.Value, now, token)).IsOpen, await db.SignupLinks.AsNoTracking()
                .AnyAsync(link => link.TenantId == tenant.Value && !link.AtLogin && link.IsOpen && link.ExpiresAt > now && link.UsedCount < link.MaxPeople, token));
        }))!;
    }

    internal static object AvailabilityKey(Guid tenant) => ("signup-available", tenant);

    /// <summary>What the form of a link asks, or, with <paramref name="door"/>, the form of the login page.</summary>
    public async Task<Result<SignupOpening>> OpenAsync(string? key, bool door, CancellationToken token)
    {
        var found = door ? await FindDoorAsync(token) : await FindOpenAsync(key, token);
        if (!found.IsSuccess) return Result<SignupOpening>.Failure(found.Error);
        var link = found.Value;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == link.TenantId).Select(item => item.Name).SingleAsync(token);
        var units = await UnitsAsync(link, token);
        var unit = link.UnitId is { } fixedUnit ? units.FirstOrDefault(item => item.Id == fixedUnit) : null;
        var sector = link.SectorId is { } fixedSector
            ? await db.CompanySectors.AsNoTracking().Where(item => item.Id == fixedSector).Select(item => new SignupPlace(item.Id, item.Name)).SingleOrDefaultAsync(token) : null;
        return Result<SignupOpening>.Success(new SignupOpening(company, unit is null ? null : new SignupPlace(unit.Id, unit.Name), sector,
            sector is null ? units : units.Select(item => item with { Sectors = [] }).ToArray(),
            Name(link.Registration), Name(link.Email), Name(link.Phone), Name(link.Picture), link.Gate == SignupGate.RosterOnly));
    }

    public async Task<Result<SignupReceipt>> RegisterAsync(SignupForm form, string address, CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } current) return Failure(UnknownLink);
        var tenant = current.Value;
        if (SignupKey.ReceiptHash(form.Receipt) is not { } receipt) return Failure(new DomainError("signup.receipt.invalid", "Recarregue a página e tente de novo."));
        // the answer of the first time did not arrive and the device sends again: it is the same person, whatever happened to the link since
        if (await ReceiptAsync(tenant, receipt, token) is { } already) return Result<SignupReceipt>.Success(already);

        var found = form.Door ? await FindDoorAsync(token) : await FindOpenAsync(form.Key, token);
        if (!found.IsSuccess) return Failure(found.Error);
        var link = found.Value;
        var (refusals, minute) = Refusals(tenant, address);
        if (await attempts.CountAsync(refusals, minute, token) >= RefusalsPerMinute) return Failure(TooMany);
        if (link.AtLogin)
        {
            // anyone who knows the company's address can send a form here: so many from one address in a minute, and no more
            var (forms, now) = SignupDoor.Forms(tenant, address, clock.GetUtcNow().UtcDateTime);
            if (await attempts.IncrementAsync(forms, now, token) > SignupDoor.PerMinute) return Failure(Busy);
        }

        var read = await ReadAsync(form, link, token);
        if (!read.IsSuccess) return Failure(read.Error);
        var person = read.Value;

        // the HR list speaks for who is on it: the name, the unit and the sector it has are the ones that count
        var line = person.Registration is { } number
            ? await db.SignupRoster.AsNoTracking().SingleOrDefaultAsync(item => item.TenantId == tenant && item.RegistrationNumber == number, token) : null;
        var known = line is not null && line.UserId is null && SignupName.IsSame(person.Name, line.Name) ? line : null;

        if (await RefusalOfPersonAsync(link, person, known is not null, token) is { } refusal) return Failure(await CountedAsync(tenant, address, refusal, token));
        // a name and a registration that are not together on the list: a slip of the finger, or someone trying one after the other
        var missed = known is null && (line is not null || await db.SignupRoster.AnyAsync(item => item.TenantId == tenant, token));
        if (known is null && link.Gate == SignupGate.RosterOnly)
        {
            await db.SignupLinks.Where(item => item.Id == link.Id).ExecuteUpdateAsync(set => set.SetProperty(item => item.Misses, item => item.Misses + 1), token);
            return Failure(await CountedAsync(tenant, address, new DomainError("signup.roster.unknown",
                "Não encontramos você na lista da empresa. Confira o nome e o login, ou fale com o RH."), token));
        }

        var login = person.Registration is { } registration ? LoginIdentifier.Create(registration) : null;
        if (login is { IsSuccess: false }) return Failure(Invalid("registration", "O login informado não é válido."));
        if (SignupPassword.Refusal(form.Password, login?.Value.Value ?? ProfileText.LoginCandidate(person.Name)) is { } weak) return Failure(Invalid("password", weak));
        // before any row is held: the hashing is the slow part
        var hash = await accounts.HashAsync(form.Password!, token);
        if (link.AtLogin)
        {
            // the first one to ask by the door finds it as it comes, and from then on it has a row to be held
            await SignupDoor.KeepAsync(db, tenant, clock.GetUtcNow(), token);
            link = await SignupDoor.ReadAsync(db, tenant, clock.GetUtcNow(), token);
        }

        // the login made from a name is drawn with the link's row held, so who signs up by the same link never disputes one;
        // by another link, or the HR sheet at the same moment, it can be taken in between: the next one is tried
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var saved = await SaveAsync(link, person, known, missed, login?.Value, hash, receipt, token);
                if (!saved.IsSuccess) return Failure(saved.Error);
                return await FinishAsync(tenant, receipt, saved.Value, token);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } violation)
            {
                db.ChangeTracker.Clear();
                // the same device sent the form twice at once: the other one is in
                if (violation.ConstraintName == SignupRequestEntityConfiguration.ReceiptIndex && await ReceiptAsync(tenant, receipt, token) is { } twice)
                    return Result<SignupReceipt>.Success(twice);
                if (login is not null) return Failure(await RefusalOfPersonAsync(link, person, false, token) ?? Waiting);
                if (attempt >= 8) return Failure(Busy);
            }
        }
    }

    /// <summary>How the request of a device stands; null when the receipt is of nobody here.</summary>
    public async Task<SignupReceipt?> StatusAsync(string? receipt, CancellationToken token) =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant && SignupKey.ReceiptHash(receipt) is { } hash ? await ReceiptAsync(tenant.Value, hash, token) : null;

    /// <summary>
    /// Whoever has just failed to sign in is someone waiting for the company, with the right password. With a wrong one
    /// the answer is the same as for a login that does not exist.
    /// </summary>
    public async Task<bool> IsWaitingAsync(string? login, string? password, CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || string.IsNullOrEmpty(password) || password.Length > SignupPassword.MaximumLength ||
            LoginIdentifier.Create(login) is not { IsSuccess: true } identifier) return false;
        var hash = await db.SignupRequests.AsNoTracking()
            .Where(item => item.TenantId == tenant.Value && item.Status == SignupStatus.Pending && item.NormalizedLogin == identifier.Value.NormalizedValue)
            .Select(item => item.PasswordHash).SingleOrDefaultAsync(token);
        return hash is not null && await accounts.MatchesAsync(hash, password, token);
    }

    private sealed record Person(string Name, string? Registration, string? Email, string? Phone, Guid? UnitId, Guid? SectorId, byte[]? Picture);

    /// <summary>The form as the server understands it; nothing the page checked is taken for granted.</summary>
    private async Task<Result<Person>> ReadAsync(SignupForm form, SignupLinkEntity link, CancellationToken token)
    {
        static Result<Person> Wrong(string field, string message) => Result<Person>.Failure(Invalid(field, message));

        if (SignupName.Clean(form.Name) is not { } name) return Wrong("name", "Escreva o seu nome completo, só com letras.");

        var registration = link.Registration == SignupField.None ? null : form.Registration;
        var number = ProfileText.RegistrationNumber(registration);
        if (!number.IsSuccess) return Wrong("registration", "O login informado não é válido.");
        if (number.Value.Value is null && link.Registration == SignupField.Required) return Wrong("registration", "Escreva o seu login.");

        var email = ProfileText.Email(link.Email == SignupField.None ? null : form.Email);
        if (!email.IsSuccess || email.Value.Value is { Length: > MaximumEmailLength }) return Wrong("email", "O e-mail informado não é válido.");
        if (email.Value.Value is null && link.Email == SignupField.Required) return Wrong("email", "Escreva o seu e-mail.");

        var phone = ProfileText.Phone(link.Phone == SignupField.None ? null : form.Phone);
        if (!phone.IsSuccess) return Wrong("phone", phone.Error.Message);
        if (phone.Value.Value is null && link.Phone == SignupField.Required) return Wrong("phone", "Escreva o seu telefone com DDD.");

        byte[]? picture = null;
        if (link.Picture != SignupField.None && !string.IsNullOrEmpty(form.PictureBase64))
        {
            try { picture = JpegPicture.Clean(Convert.FromBase64String(form.PictureBase64)); }
            catch (FormatException) { picture = null; }
            if (picture is null) return Wrong("picture", "Não foi possível ler a foto. Escolha outra.");
        }

        if (picture is null && link.Picture == SignupField.Required) return Wrong("picture", "Tire ou escolha uma foto.");

        // a unit and a sector of this company, and the sector one of that unit: never what came, if it is not on the list
        var units = await UnitsAsync(link, token);
        var unitId = link.UnitId ?? form.UnitId;
        var unit = units.FirstOrDefault(item => item.Id == unitId);
        if (units.Count > 0 && unit is null) return Wrong("unit", "Escolha a sua unidade.");
        var sectorId = link.SectorId;
        if (sectorId is null && unit is { Sectors.Count: > 0 })
        {
            if (unit.Sectors.All(item => item.Id != form.SectorId)) return Wrong("sector", "Escolha o seu setor.");
            sectorId = form.SectorId;
        }

        return Result<Person>.Success(new Person(name, number.Value.Value, email.Value.Value, phone.Value.Value, unit?.Id, sectorId, picture));
    }

    /// <summary>
    /// Someone of the company, or someone waiting, already has this registration. Who is on the list is not held by someone
    /// waiting with their number: that one is not them, and the company sees it with the reason.
    /// </summary>
    private async Task<DomainError?> RefusalOfPersonAsync(SignupLinkEntity link, Person person, bool onTheList, CancellationToken token)
    {
        if (person.Registration is not { } number || LoginIdentifier.Create(number) is not { IsSuccess: true } login) return null;
        var tenant = link.TenantId;
        var owners = await db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenant && (user.NormalizedEmployeeIdentifier == login.Value.NormalizedValue || user.RegistrationNumber == number))
            .Select(user => user.DisplayName).ToListAsync(token);
        // the login page is in front of anyone: there, only who says the name of a login is told that it exists. Whoever tries
        // one number after the other learns nothing, waits with the others, and the company sees that the login has an owner
        if (owners.Count > 0 && (!link.AtLogin || owners.Any(owner => SignupName.IsSame(person.Name, owner))))
            return new DomainError("signup.person.exists", "Já existe um acesso com esse login. Confira o número. Se for o seu, entre com a sua senha ou fale com o RH.");
        return !onTheList && await db.SignupRequests.AnyAsync(item => item.TenantId == tenant && item.Status == SignupStatus.Pending &&
            (item.NormalizedLogin == login.Value.NormalizedValue || item.RegistrationNumber == number), token) ? Waiting : null;
    }

    /// <summary>Saves the person, in the company (on the list) or in the line to be let in. One transaction: the place in the link, the line of the list and the account go together.</summary>
    private async Task<Result<SignupRequestEntity>> SaveAsync(SignupLinkEntity link, Person person, SignupRosterEntity? known, bool missed, LoginIdentifier? registered,
        string hash, string receipt, CancellationToken token)
    {
        var tenant = link.TenantId;
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(token);

        // takes a place, if the link is still this one, open and with room; who comes at the same moment waits here
        var miss = missed ? 1 : 0;
        var taken = await db.SignupLinks
            .Where(item => item.Id == link.Id && item.KeyHash == link.KeyHash && item.IsOpen && item.ExpiresAt > now && item.UsedCount < item.MaxPeople)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.UsedCount, item => item.UsedCount + 1).SetProperty(item => item.Misses, item => item.Misses + miss), token);
        if (taken == 0) return Result<SignupRequestEntity>.Failure(await WhyClosedAsync(link.Id, link.KeyHash, token));
        // the line of the door has an end: past it, nobody else asks by it until someone of the company looks at who is there
        if (link.AtLogin)
        {
            var limit = SignupDoor.WaitingLimit(await db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => item.MaxPeople).SingleAsync(token));
            if (await db.SignupRequests.CountAsync(item => item.LinkId == link.Id && item.Status == SignupStatus.Pending, token) >= limit)
                return Result<SignupRequestEntity>.Failure(DoorFull);
        }

        var login = registered ?? await accounts.FreeLoginAsync(tenant, person.Name, token);

        // only where the company turned it on: on the list, by a link nobody has been guessing with, with a place in what the
        // company bought, and the line still free: in. Otherwise it waits with the others, for a person to look. By the
        // login page it always waits
        // a direct link, or the login page made direct, lets in whoever signs up, on the list or not
        var direct = link.Gate == SignupGate.Direct;
        var enters = (direct || (known is not null && !link.AtLogin && link.Instant && !await IsGuardedAsync(link.Id, token))) && await PeopleLimit.CheckAsync(db, tenant, 1, token) is null;
        var accountId = Guid.Empty;
        if (enters)
        {
            var account = known is null
                ? accounts.Add(tenant, await accounts.ParticipantRoleAsync(token), login, person.Name, hash, now, person.Registration, person.Email, person.Phone, person.UnitId, person.SectorId)
                : accounts.Add(tenant, await accounts.ParticipantRoleAsync(token), login, known.Name, hash, now, person.Registration, person.Email, person.Phone,
                    known.UnitId ?? person.UnitId, known.UnitId is null ? known.SectorId ?? person.SectorId : known.SectorId);
            if (person.Picture is { } own) accounts.AddPicture(account, own, SignupAccounts.PictureVersion(own), now);
            accountId = account.Id;
            if (known is not null)
            {
                enters = await db.SignupRoster.Where(item => item.Id == known.Id && item.UserId == null)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.UserId, accountId).SetProperty(item => item.ClaimedAt, now), token) == 1;
                if (!enters) db.ChangeTracker.Clear();
            }
        }

        var request = new SignupRequestEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenant,
            LinkId = link.Id,
            LinkName = link.Name,
            Status = enters ? SignupStatus.Approved : SignupStatus.Pending,
            ReceiptHash = receipt,
            CreatedAt = now,
            DecidedAt = enters ? now : null,
            UserId = enters ? accountId : null
        };
        if (!enters)
        {
            request.Name = person.Name;
            request.NameKey = ProfileText.CatalogKey(person.Name);
            request.RegistrationNumber = person.Registration;
            request.Email = person.Email;
            request.Phone = person.Phone;
            request.UnitId = person.UnitId;
            request.SectorId = person.SectorId;
            request.Login = login.Value;
            request.NormalizedLogin = login.NormalizedValue;
            request.LoginGenerated = registered is null;
            request.PasswordHash = hash;
            request.Picture = person.Picture;
            request.PictureVersion = person.Picture is { } waiting ? SignupAccounts.PictureVersion(waiting) : null;
        }

        db.SignupRequests.Add(request);
        await audit.WriteAsync(new AuditRecord(Actor, new TenantId(tenant), !enters ? "signup.request.received" : known is null ? "signup.request.entered_by_link" : "signup.request.entered_by_list", "signup_request",
            request.Id.ToString("D"), now), token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<SignupRequestEntity>.Success(request);
    }

    private async Task<bool> IsGuardedAsync(Guid linkId, CancellationToken token)
    {
        var link = await db.SignupLinks.AsNoTracking().Where(item => item.Id == linkId).Select(item => new { item.Misses, item.MaxPeople }).SingleAsync(token);
        return link.Misses >= SignupLinkEntity.MissLimit(link.MaxPeople);
    }

    private async Task<Result<SignupReceipt>> FinishAsync(Guid tenant, string receipt, SignupRequestEntity request, CancellationToken token)
    {
        db.ChangeTracker.Clear();
        if (request.UserId is { } user)
        {
            try
            {
                await CompanyRegistryService.LinkPlacedAsync(db, tenant, token);
                // someone who arrives while a training is live starts with its days already there
                await distribution.EnsureAssignmentsAsync(tenant, [user], token);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // the account is there; the participant's home gives the days on the first visit
                logger.LogWarning(exception, "The trainings of a person who signed up could not be given yet");
                db.ChangeTracker.Clear();
            }
        }

        return await ReceiptAsync(tenant, receipt, token) is { } answer
            ? Result<SignupReceipt>.Success(answer) : Failure(new DomainError("signup.failed", "Não foi possível concluir. Tente de novo."));
    }

    private async Task<SignupReceipt?> ReceiptAsync(Guid tenant, string receipt, CancellationToken token)
    {
        var request = await db.SignupRequests.AsNoTracking().Where(item => item.TenantId == tenant && item.ReceiptHash == receipt)
            .Select(item => new { item.Status, item.UserId, item.Login, item.Name, item.UnitId, item.SectorId }).SingleOrDefaultAsync(token);
        if (request is null) return null;
        if (request.Status == SignupStatus.Pending)
        {
            var (unit, sector) = await PlaceNamesAsync(request.UnitId, request.SectorId, token);
            return new SignupReceipt(SignupReceipt.Pending, request.Login, request.Name, unit, sector);
        }

        var account = request.Status != SignupStatus.Approved ? null : await db.Users.AsNoTracking().Where(user => user.Id == request.UserId && user.IsActive)
            .Select(user => new { user.EmployeeIdentifier, user.DisplayName, user.UnitId, user.SectorId }).SingleOrDefaultAsync(token);
        if (account is null) return new SignupReceipt(SignupReceipt.Refused);
        var (accountUnit, accountSector) = await PlaceNamesAsync(account.UnitId, account.SectorId, token);
        return new SignupReceipt(SignupReceipt.Approved, account.EmployeeIdentifier, account.DisplayName, accountUnit, accountSector);
    }

    private async Task<(string? Unit, string? Sector)> PlaceNamesAsync(Guid? unitId, Guid? sectorId, CancellationToken token) =>
        (unitId is null ? null : await db.CompanyUnits.AsNoTracking().Where(item => item.Id == unitId).Select(item => item.Name).SingleOrDefaultAsync(token),
            sectorId is null ? null : await db.CompanySectors.AsNoTracking().Where(item => item.Id == sectorId).Select(item => item.Name).SingleOrDefaultAsync(token));

    /// <summary>The active units a person of this link may be of, each with its active sectors; only its own when the link has one, and none when it does not ask.</summary>
    private async Task<IReadOnlyList<SignupUnit>> UnitsAsync(SignupLinkEntity link, CancellationToken token)
    {
        if (!link.AskPlace) return [];
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == link.TenantId && item.IsActive && (link.UnitId == null || item.Id == link.UnitId))
            .OrderBy(item => item.Name).Select(item => new { item.Id, item.Name }).ToListAsync(token);
        if (units.Count == 0) return [];
        var sectors = await (from pair in db.CompanyUnitSectors.AsNoTracking()
                             join sector in db.CompanySectors.AsNoTracking() on pair.SectorId equals sector.Id
                             where pair.TenantId == link.TenantId && sector.IsActive
                             orderby sector.Name
                             select new { pair.UnitId, sector.Id, sector.Name }).ToListAsync(token);
        var byUnit = sectors.ToLookup(item => item.UnitId, item => new SignupPlace(item.Id, item.Name));
        return units.Select(unit => new SignupUnit(unit.Id, unit.Name, byUnit[unit.Id].ToArray())).ToArray();
    }

    private async Task<Result<SignupLinkEntity>> FindOpenAsync(string? typed, CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || SignupKey.Normalize(typed) is not { } key) return Result<SignupLinkEntity>.Failure(UnknownLink);
        var hash = SignupKey.Hash(key);
        // the key of one company opens nothing at another's address
        var link = await db.SignupLinks.AsNoTracking().SingleOrDefaultAsync(item => item.KeyHash == hash && item.TenantId == tenant.Value && !item.AtLogin, token);
        if (link is null) return Result<SignupLinkEntity>.Failure(UnknownLink);
        return Closed(link) is { } closed ? Result<SignupLinkEntity>.Failure(closed) : Result<SignupLinkEntity>.Success(link);
    }

    /// <summary>The door of the login page at this address, while the company keeps it open.</summary>
    private async Task<Result<SignupLinkEntity>> FindDoorAsync(CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant) return Result<SignupLinkEntity>.Failure(UnknownLink);
        var door = await SignupDoor.ReadAsync(db, tenant.Value, clock.GetUtcNow(), token);
        return Closed(door) is { } closed ? Result<SignupLinkEntity>.Failure(closed) : Result<SignupLinkEntity>.Success(door);
    }

    private async Task<DomainError> WhyClosedAsync(Guid linkId, string keyHash, CancellationToken token)
    {
        var link = await db.SignupLinks.AsNoTracking().SingleOrDefaultAsync(item => item.Id == linkId && item.KeyHash == keyHash, token);
        return link is null ? UnknownLink : Closed(link) ?? UnknownLink;
    }

    private DomainError? Closed(SignupLinkEntity link) =>
        link.AtLogin ? link.IsOpen ? null : DoorClosed
        : !link.IsOpen ? new DomainError("signup.link.closed", "Este link de cadastro foi encerrado pela empresa. Peça um novo a quem enviou.")
        : link.ExpiresAt <= clock.GetUtcNow() ? new DomainError("signup.link.expired", "O prazo deste link de cadastro terminou. Peça um novo a quem enviou.")
        : link.UsedCount >= link.MaxPeople ? new DomainError("signup.link.full", "As vagas deste link de cadastro acabaram. Peça um novo a quem enviou.")
        : null;

    /// <summary>
    /// The refusal, counted: it tells whether a registration exists, so one address gets a limited number of them in a
    /// minute. A whole factory behind one address gets through; someone trying numbers one by one does not get far.
    /// </summary>
    private async Task<DomainError> CountedAsync(Guid tenant, string address, DomainError refusal, CancellationToken token)
    {
        var (key, minute) = Refusals(tenant, address);
        return await attempts.IncrementAsync(key, minute, token) > RefusalsPerMinute ? TooMany : refusal;
    }

    /// <summary>Where the refusals of an address are counted, this minute.</summary>
    public static (string Key, DateTimeOffset Minute) Refusals(Guid tenant, string address, DateTime now) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"signup|{tenant:D}|{address}"))),
            new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero));

    private (string Key, DateTimeOffset Minute) Refusals(Guid tenant, string address) => Refusals(tenant, address, clock.GetUtcNow().UtcDateTime);

    private static DomainError TooMany => new("signup.too_many", "Muitas tentativas. Espere um minuto e tente de novo.");

    private static string Name(SignupField field) => field switch { SignupField.Required => "required", SignupField.Optional => "optional", _ => "none" };

    private static DomainError UnknownLink => new("signup.link.unknown", "Não encontramos esta chave de acesso. Confira o link ou peça um novo a quem enviou.");

    private static DomainError Waiting => new("signup.person.waiting", "Já existe um pedido com esse login esperando a empresa liberar.");

    private static DomainError Busy => new("signup.busy", "Muita gente se cadastrando agora. Tente de novo em instantes.");

    private static DomainError DoorClosed => new("signup.door.closed", "A empresa não está recebendo cadastros pela tela de login. Peça o link de cadastro ao RH.");

    private static DomainError DoorFull => new("signup.door.full", "Muita gente já pediu o cadastro e espera a empresa liberar. Tente mais tarde ou fale com o RH.");

    private static DomainError Invalid(string field, string message) => new($"signup.{field}.invalid", message);

    private static Result<SignupReceipt> Failure(DomainError error) => Result<SignupReceipt>.Failure(error);
}
