using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>
/// A link as the company sees it. <c>Key</c> is null when it can no longer be shown: the link works, and changing its key
/// shows a new one. <c>Guarded</c>: too many wrong guesses by it, so the HR list lets nobody in until someone looks.
/// </summary>
public sealed record SignupLinkView(Guid Id, string Name, string? Key, string State, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, int UsedCount, int Waiting,
    DateTimeOffset ExpiresAt, bool IsOpen, string Registration, string Email, string Phone, string Picture, DateTimeOffset CreatedAt, int Misses, bool Guarded, bool Instant, bool Direct);

/// <summary>
/// The door of the login page as the company sees it: whether it is open, what it asks and how many wait by it.
/// <c>Full</c>: as many as may wait at the same time are waiting, and nobody else asks by it until someone decides.
/// <c>Id</c> is null while nobody used or changed it.
/// </summary>
public sealed record SignupDoorView(Guid? Id, bool IsOpen, bool RosterOnly, bool AskPlace, string Registration, string Email, string Phone, string Picture, int Waiting, int UsedCount, bool Full,
    bool Direct);

/// <summary><c>Direct</c>: who signs up by the login page is in at once, without anyone looking.</summary>
public sealed record SignupDoorChange(bool IsOpen, bool RosterOnly, bool AskPlace, string? Registration, string? Email, string? Phone, string? Picture, bool Direct = false);

/// <summary>
/// <c>PrimaryColor</c> is the company's own: the badge and the poster are of it also when who looks is the operation. A
/// coordinator has the links and the waiting of their units; the HR list, how many the company has and the door of the
/// login page are the company's, and come empty to them (<c>Door</c>, <c>MaxPeople</c> null).
/// </summary>
public sealed record SignupDesk(string CompanyKey, string PrimaryColor, IReadOnlyList<SignupLinkView> Links, int Waiting, int RosterTotal, int RosterClaimed, int People, int? MaxPeople,
    SignupDoorView? Door);

public sealed record SignupLinkChange(string? Name, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, DateTimeOffset ExpiresAt, bool IsOpen,
    string? Registration, string? Email, string? Phone, string? Picture, bool Instant = false, bool Direct = false);

/// <summary>The key the company writes for a link; empty, one is drawn.</summary>
public sealed record SignupKeyChange(string? Key);

/// <summary>
/// The ways in a company hands out, its links and the door of its login page: made, changed, closed and given a new key
/// by its administration, or by the operation inside it. A coordinator has the links of their units: of one unit each,
/// and that let nobody in without someone deciding.
/// </summary>
public sealed class SignupLinkService(
    PlatformDbContext db,
    ITenantContext tenantContext,
    ICurrentActor actor,
    CompanyPeople managers,
    IAuditTrail audit,
    IDataProtectionProvider protection,
    IMemoryCache cache,
    TimeProvider clock)
{
    public const int MaximumLinks = 50;
    public const int MaximumPlaces = 20_000;
    private const int MaximumNameLength = 80;
    private static readonly TimeSpan LongestLife = TimeSpan.FromDays(366);

    public async Task<Result<SignupDesk>> DeskAsync(CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<SignupDesk>.Failure(guard.Error);
        var (tenant, reach, _) = guard.Value;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => new { item.Key, item.PrimaryColor, item.MaxPeople }).SingleAsync(token);
        var links = await db.SignupLinks.AsNoTracking().Where(item => item.TenantId == tenant && !item.AtLogin).OrderByDescending(item => item.CreatedAt).ToListAsync(token);
        if (!reach.WholeCompany)
        {
            var own = links.Where(link => IsTheirs(reach, link)).ToArray();
            var asking = await SignupDeskService.Within(db.SignupRequests.AsNoTracking().Where(item => item.TenantId == tenant && item.Status == SignupStatus.Pending),
                reach.Narrow(PeopleScope.Everyone)).GroupBy(item => item.LinkId).Select(group => new { LinkId = group.Key, Count = group.Count() }).ToListAsync(token);
            return Result<SignupDesk>.Success(new SignupDesk(company.Key, company.PrimaryColor,
                own.Select(link => View(link, asking.Where(item => item.LinkId == link.Id).Sum(item => item.Count))).ToArray(),
                asking.Sum(item => item.Count), 0, 0, 0, null, null));
        }

        var door = await SignupDoorRows.ReadAsync(db, tenant, clock.GetUtcNow(), token);
        var waiting = await db.SignupRequests.AsNoTracking().Where(item => item.TenantId == tenant && item.Status == SignupStatus.Pending)
            .GroupBy(item => item.LinkId).Select(group => new { LinkId = group.Key, Count = group.Count() }).ToListAsync(token);
        var byLink = waiting.Where(item => item.LinkId != null).ToDictionary(item => item.LinkId!.Value, item => item.Count);
        return Result<SignupDesk>.Success(new SignupDesk(company.Key, company.PrimaryColor,
            links.Select(link => View(link, byLink.GetValueOrDefault(link.Id))).ToArray(),
            waiting.Sum(item => item.Count),
            await db.SignupRoster.CountAsync(item => item.TenantId == tenant, token),
            await db.SignupRoster.CountAsync(item => item.TenantId == tenant && item.UserId != null, token),
            await PeopleLimit.CountAsync(db, tenant, token), company.MaxPeople, View(door, byLink.GetValueOrDefault(door.Id), company.MaxPeople)));
    }

    /// <summary>The company opens or closes its door at the login page, and says what it asks. Nobody who is waiting by it leaves.</summary>
    public async Task<Result<SignupDoorView>> ChangeDoorAsync(SignupDoorChange change, CancellationToken token)
    {
        var guard = await managers.AdministratorAsync(token);
        if (!guard.IsSuccess) return Result<SignupDoorView>.Failure(guard.Error);
        var tenant = guard.Value.Tenant;
        if (!TryField(change.Registration, out var registration) || !TryField(change.Email, out var email) || !TryField(change.Phone, out var phone) || !TryField(change.Picture, out var picture))
            return Result<SignupDoorView>.Failure(new DomainError("signup.link.fields", "Escolha o que pedir no cadastro."));
        if (change.RosterOnly && registration != SignupField.Required)
            return Result<SignupDoorView>.Failure(new DomainError("signup.link.fields", "Para conferir pela lista do RH, o login (matrícula) precisa ser obrigatório."));

        await SignupDoorRows.KeepAsync(db, tenant, clock.GetUtcNow(), token);
        var door = await db.SignupLinks.SingleAsync(item => item.TenantId == tenant && item.AtLogin, token);
        door.IsOpen = change.IsOpen;
        door.Gate = change.Direct ? SignupGate.Direct : change.RosterOnly ? SignupGate.RosterOnly : SignupGate.Approval;
        door.AskPlace = change.AskPlace;
        door.Registration = registration;
        door.Email = email;
        door.Phone = phone;
        door.Picture = picture;
        await WriteAsync(door, "signup.door.changed", token);
        await db.SaveChangesAsync(token);
        cache.Remove(SignupCache.AvailabilityKey(tenant));
        return Result<SignupDoorView>.Success(View(door, await db.SignupRequests.CountAsync(item => item.LinkId == door.Id && item.Status == SignupStatus.Pending, token),
            await db.Tenants.Where(item => item.Id == tenant).Select(item => item.MaxPeople).SingleAsync(token)));
    }

    public async Task<Result<SignupLinkView>> CreateAsync(SignupLinkChange change, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Failure(guard.Error.Code, guard.Error.Message);
        var (tenant, reach, _) = guard.Value;
        if (await db.SignupLinks.CountAsync(item => item.TenantId == tenant && !item.AtLogin, token) >= MaximumLinks)
            return Failure("signup.link.too_many", $"A empresa pode ter até {MaximumLinks} links. Exclua um antigo para criar outro.");

        var link = new SignupLinkEntity { Id = Guid.NewGuid(), TenantId = tenant, CreatedAt = clock.GetUtcNow(), CreatedBy = Guid.TryParse(actor.UserId, out var by) ? by : Guid.Empty };
        if (await ApplyAsync(link, change, reach, token) is { } wrong) return Failure(wrong.Code, wrong.Message);
        SetKey(link);
        db.SignupLinks.Add(link);
        return await SaveAsync(link, "signup.link.created", token);
    }

    public async Task<Result<SignupLinkView>> ChangeAsync(Guid id, SignupLinkChange change, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Failure(found.Error.Code, found.Error.Message);
        var manager = await managers.ManagerAsync(token);
        if (!manager.IsSuccess) return Failure(manager.Error.Code, manager.Error.Message);
        if (await ApplyAsync(found.Value, change, manager.Value.Reach, token) is { } wrong) return Failure(wrong.Code, wrong.Message);
        return await SaveAsync(found.Value, "signup.link.changed", token);
    }

    /// <summary>
    /// A leaked link dies here, or the company writes a key of its own: the old key opens nothing from now on. Who signed up
    /// by it stays. Without a key written, one is drawn.
    /// </summary>
    public async Task<Result<SignupLinkView>> ChangeKeyAsync(Guid id, string? written, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Failure(found.Error.Code, found.Error.Message);
        string? chosen = null;
        if (!string.IsNullOrWhiteSpace(written))
        {
            chosen = SignupKey.Chosen(written);
            if (chosen is null)
                return Failure("signup.key.invalid", $"A chave precisa ter de {SignupKey.MinimumLength} a {SignupKey.MaximumLength} letras (sem acento) e números. Pode usar traço.");
            var hash = SignupKey.Hash(SignupKey.Normalize(chosen)!);
            if (await db.SignupLinks.AcrossCompanies().AnyAsync(item => item.KeyHash == hash && item.Id != id, token)) return Taken;
        }

        SetKey(found.Value, chosen);
        found.Value.Misses = 0;
        try { return await SaveAsync(found.Value, "signup.link.key_changed", token); }
        // another link took the same key a moment before
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return Taken;
        }
    }

    private static Result<SignupLinkView> Taken => Failure("signup.key.taken", "Essa chave já está em uso. Escolha outra.");

    /// <summary>Someone of the company looked at the wrong guesses and it is their own people: the list lets in by itself again.</summary>
    public async Task<Result<SignupLinkView>> TrustAsync(Guid id, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Failure(found.Error.Code, found.Error.Message);
        found.Value.Misses = 0;
        return await SaveAsync(found.Value, "signup.link.trusted", token);
    }

    public async Task<Result<bool>> RemoveAsync(Guid id, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        db.SignupLinks.Remove(found.Value);
        await WriteAsync(found.Value, "signup.link.removed", token);
        await db.SaveChangesAsync(token);
        cache.Remove(SignupCache.AvailabilityKey(found.Value.TenantId));
        return Result<bool>.Success(true);
    }

    /// <summary>A coordinator's: of a unit they reach, and that lets nobody in by itself.</summary>
    private static bool IsTheirs(CompanyReach reach, SignupLinkEntity link) =>
        reach.WholeCompany || (reach.Covers(link.UnitId) && !link.Instant && link.Gate == SignupGate.Approval);

    private async Task<DomainError?> ApplyAsync(SignupLinkEntity link, SignupLinkChange change, CompanyReach reach, CancellationToken token)
    {
        var tenant = link.TenantId;
        if (!reach.WholeCompany)
        {
            if (change.UnitId is null || !reach.Covers(change.UnitId)) return new DomainError("signup.link.unit", "Escolha uma unidade que você coordena.");
            if (change.Instant || change.RosterOnly || change.Direct) return new DomainError("signup.forbidden", "Entrar na hora e a lista do RH são do administrador da empresa.");
        }

        var name = string.Join(' ', (change.Name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length is 0 or > MaximumNameLength) return new DomainError("signup.link.name", $"Dê um nome ao link, de até {MaximumNameLength} caracteres.");
        if (change.MaxPeople is < 1 or > MaximumPlaces) return new DomainError("signup.link.places", $"O link pode ter de 1 a {MaximumPlaces:N0} vagas.");
        var now = clock.GetUtcNow();
        // a link whose date is not being changed may be closed, or renamed, after it
        if (change.ExpiresAt != link.ExpiresAt && (change.ExpiresAt <= now || change.ExpiresAt > now + LongestLife))
            return new DomainError("signup.link.expires", "Escolha uma data de hoje até um ano à frente.");
        if (change.UnitId is { } unit && !await db.CompanyUnits.AnyAsync(item => item.Id == unit && item.TenantId == tenant && item.IsActive, token))
            return new DomainError("signup.link.unit", "A unidade não está na lista da empresa.");
        if (change.SectorId is { } sector && (change.UnitId is null ||
            !await db.CompanyUnitSectors.AnyAsync(item => item.UnitId == change.UnitId && item.SectorId == sector && item.TenantId == tenant, token)))
            return new DomainError("signup.link.sector", "O setor não é desta unidade.");
        if (!TryField(change.Registration, out var registration) || !TryField(change.Email, out var email) || !TryField(change.Phone, out var phone) || !TryField(change.Picture, out var picture))
            return new DomainError("signup.link.fields", "Escolha o que pedir no cadastro.");
        // the list is checked by the registration: without asking for it nobody would be found there
        if ((change.RosterOnly || change.Instant) && !change.Direct && registration != SignupField.Required)
            return new DomainError("signup.link.fields", "Para conferir pela lista do RH, o login (matrícula) precisa ser obrigatório.");
        // who comes in by themselves signs in with the login they write
        if (change.Direct) registration = SignupField.Required;

        link.Name = name;
        link.MaxPeople = change.MaxPeople;
        link.ExpiresAt = change.ExpiresAt.ToUniversalTime();
        link.UnitId = change.UnitId;
        link.SectorId = change.SectorId;
        link.Gate = change.Direct ? SignupGate.Direct : change.RosterOnly ? SignupGate.RosterOnly : SignupGate.Approval;
        link.Instant = change.Instant && !change.Direct;
        link.IsOpen = change.IsOpen;
        link.Registration = registration;
        link.Email = email;
        link.Phone = phone;
        link.Picture = picture;
        return null;
    }

    private static bool TryField(string? value, out SignupField field)
    {
        (var known, field) = value switch
        {
            "none" => (true, SignupField.None),
            "optional" => (true, SignupField.Optional),
            "required" => (true, SignupField.Required),
            _ => (false, SignupField.None)
        };
        return known;
    }

    private async Task<Result<SignupLinkEntity>> FindAsync(Guid id, CancellationToken token)
    {
        var guard = await managers.ManagerAsync(token);
        if (!guard.IsSuccess) return Result<SignupLinkEntity>.Failure(guard.Error);
        // the door of the login page is not one of the links: it has no key, no end, and is never taken away
        var link = await db.SignupLinks.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == guard.Value.Tenant && !item.AtLogin, token);
        return link is null || !IsTheirs(guard.Value.Reach, link)
            ? Result<SignupLinkEntity>.Failure(new DomainError("signup.link.not_found", "O link não foi encontrado."))
            : Result<SignupLinkEntity>.Success(link);
    }

    private async Task<Result<SignupLinkView>> SaveAsync(SignupLinkEntity link, string action, CancellationToken token)
    {
        await WriteAsync(link, action, token);
        await db.SaveChangesAsync(token);
        cache.Remove(SignupCache.AvailabilityKey(link.TenantId));
        return Result<SignupLinkView>.Success(View(link, await db.SignupRequests.CountAsync(item => item.LinkId == link.Id && item.Status == SignupStatus.Pending, token)));
    }

    private Task WriteAsync(SignupLinkEntity link, string action, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "signup_link", link.Id.ToString("D"), clock.GetUtcNow()), token);

    private IDataProtector Protector => protection.CreateProtector("SipatOnline.Signup.LinkKey");

    private void SetKey(SignupLinkEntity link, string? chosen = null)
    {
        var key = chosen ?? SignupKey.Generate();
        link.KeyHash = SignupKey.Hash(SignupKey.Normalize(key)!);
        link.KeySealed = Protector.Protect(key);
        link.KeyChangedAt = clock.GetUtcNow();
    }

    private string? Shown(SignupLinkEntity link)
    {
        try { return SignupKey.Shown(Protector.Unprotect(link.KeySealed)); }
        // the application's keys were lost (a restore without them): the link still answers by its hash
        catch (CryptographicException) { return null; }
    }

    private SignupLinkView View(SignupLinkEntity link, int waiting) => new(link.Id, link.Name, Shown(link),
        !link.IsOpen ? "closed" : link.ExpiresAt <= clock.GetUtcNow() ? "expired" : link.UsedCount >= link.MaxPeople ? "full" : "open",
        link.UnitId, link.SectorId, link.Gate == SignupGate.RosterOnly, link.MaxPeople, link.UsedCount, waiting, link.ExpiresAt, link.IsOpen,
        SignupFieldText.Of(link.Registration), SignupFieldText.Of(link.Email), SignupFieldText.Of(link.Phone), SignupFieldText.Of(link.Picture), link.CreatedAt, link.Misses, link.Misses >= SignupLinkEntity.MissLimit(link.MaxPeople), link.Instant, link.Gate == SignupGate.Direct);

    private static SignupDoorView View(SignupLinkEntity door, int waiting, int? maxPeople) => new(door.Id == Guid.Empty ? null : door.Id,
        door.IsOpen, door.Gate == SignupGate.RosterOnly, door.AskPlace, SignupFieldText.Of(door.Registration), SignupFieldText.Of(door.Email), SignupFieldText.Of(door.Phone), SignupFieldText.Of(door.Picture), waiting, door.UsedCount, waiting >= SignupDoor.WaitingLimit(maxPeople),
        door.Gate == SignupGate.Direct);

    private static Result<SignupLinkView> Failure(string code, string message) => Result<SignupLinkView>.Failure(new DomainError(code, message));
}
