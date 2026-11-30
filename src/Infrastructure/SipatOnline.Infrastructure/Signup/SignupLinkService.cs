using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>
/// A link as the company sees it. <c>Key</c> is null when it can no longer be shown: the link works, and changing its key
/// shows a new one. <c>Guarded</c>: too many wrong guesses by it, so the HR list lets nobody in until someone looks.
/// </summary>
public sealed record SignupLinkView(Guid Id, string Name, string? Key, string State, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, int UsedCount, int Waiting,
    DateTimeOffset ExpiresAt, bool IsOpen, string Registration, string Email, string Phone, string Picture, DateTimeOffset CreatedAt, int Misses, bool Guarded, bool Instant);

/// <summary><c>PrimaryColor</c> is the company's own: the badge and the poster are of it also when who looks is the operation.</summary>
public sealed record SignupDesk(string CompanyKey, string PrimaryColor, IReadOnlyList<SignupLinkView> Links, int Waiting, int RosterTotal, int RosterClaimed, int People, int? MaxPeople);

public sealed record SignupLinkChange(string? Name, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, DateTimeOffset ExpiresAt, bool IsOpen,
    string? Registration, string? Email, string? Phone, string? Picture, bool Instant = false);

/// <summary>The links a company hands out: made, changed, closed and given a new key by its administration, or by the operation inside it.</summary>
public sealed class SignupLinkService(
    PlatformDbContext db,
    ITenantContext tenantContext,
    ICurrentActor actor,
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
        var guard = EmployeeCredentialService.CheckManager(tenantContext, actor);
        if (!guard.IsSuccess) return Result<SignupDesk>.Failure(guard.Error);
        var tenant = guard.Value;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => new { item.Key, item.PrimaryColor, item.MaxPeople }).SingleAsync(token);
        var links = await db.SignupLinks.AsNoTracking().Where(item => item.TenantId == tenant).OrderByDescending(item => item.CreatedAt).ToListAsync(token);
        var waiting = await db.SignupRequests.AsNoTracking().Where(item => item.TenantId == tenant && item.Status == SignupStatus.Pending)
            .GroupBy(item => item.LinkId).Select(group => new { LinkId = group.Key, Count = group.Count() }).ToListAsync(token);
        var byLink = waiting.Where(item => item.LinkId != null).ToDictionary(item => item.LinkId!.Value, item => item.Count);
        return Result<SignupDesk>.Success(new SignupDesk(company.Key, company.PrimaryColor,
            links.Select(link => View(link, byLink.GetValueOrDefault(link.Id))).ToArray(),
            waiting.Sum(item => item.Count),
            await db.SignupRoster.CountAsync(item => item.TenantId == tenant, token),
            await db.SignupRoster.CountAsync(item => item.TenantId == tenant && item.UserId != null, token),
            await PeopleLimit.CountAsync(db, tenant, token), company.MaxPeople));
    }

    public async Task<Result<SignupLinkView>> CreateAsync(SignupLinkChange change, CancellationToken token)
    {
        var guard = EmployeeCredentialService.CheckManager(tenantContext, actor);
        if (!guard.IsSuccess) return Failure(guard.Error.Code, guard.Error.Message);
        var tenant = guard.Value;
        if (await db.SignupLinks.CountAsync(item => item.TenantId == tenant, token) >= MaximumLinks)
            return Failure("signup.link.too_many", $"A empresa pode ter até {MaximumLinks} links. Exclua um antigo para criar outro.");

        var link = new SignupLinkEntity { Id = Guid.NewGuid(), TenantId = tenant, CreatedAt = clock.GetUtcNow(), CreatedBy = Guid.TryParse(actor.UserId, out var by) ? by : Guid.Empty };
        if (await ApplyAsync(link, change, tenant, token) is { } wrong) return Failure(wrong.Code, wrong.Message);
        SetKey(link);
        db.SignupLinks.Add(link);
        return await SaveAsync(link, "signup.link.created", token);
    }

    public async Task<Result<SignupLinkView>> ChangeAsync(Guid id, SignupLinkChange change, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Failure(found.Error.Code, found.Error.Message);
        if (await ApplyAsync(found.Value, change, found.Value.TenantId, token) is { } wrong) return Failure(wrong.Code, wrong.Message);
        return await SaveAsync(found.Value, "signup.link.changed", token);
    }

    /// <summary>A leaked link dies here: the old key opens nothing from now on. Who signed up by it stays.</summary>
    public async Task<Result<SignupLinkView>> ChangeKeyAsync(Guid id, CancellationToken token)
    {
        var found = await FindAsync(id, token);
        if (!found.IsSuccess) return Failure(found.Error.Code, found.Error.Message);
        SetKey(found.Value);
        found.Value.Misses = 0;
        return await SaveAsync(found.Value, "signup.link.key_changed", token);
    }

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
        cache.Remove(SignupService.AvailabilityKey(found.Value.TenantId));
        return Result<bool>.Success(true);
    }

    private async Task<DomainError?> ApplyAsync(SignupLinkEntity link, SignupLinkChange change, Guid tenant, CancellationToken token)
    {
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
        if ((change.RosterOnly || change.Instant) && registration != SignupField.Required)
            return new DomainError("signup.link.fields", "Para conferir pela lista do RH, o login (matrícula) precisa ser obrigatório.");

        link.Name = name;
        link.MaxPeople = change.MaxPeople;
        link.ExpiresAt = change.ExpiresAt.ToUniversalTime();
        link.UnitId = change.UnitId;
        link.SectorId = change.SectorId;
        link.Gate = change.RosterOnly ? SignupGate.RosterOnly : SignupGate.Approval;
        link.Instant = change.Instant;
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

    private static string Text(SignupField field) => field switch { SignupField.Required => "required", SignupField.Optional => "optional", _ => "none" };

    private async Task<Result<SignupLinkEntity>> FindAsync(Guid id, CancellationToken token)
    {
        var guard = EmployeeCredentialService.CheckManager(tenantContext, actor);
        if (!guard.IsSuccess) return Result<SignupLinkEntity>.Failure(guard.Error);
        var link = await db.SignupLinks.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == guard.Value, token);
        return link is null
            ? Result<SignupLinkEntity>.Failure(new DomainError("signup.link.not_found", "O link não foi encontrado."))
            : Result<SignupLinkEntity>.Success(link);
    }

    private async Task<Result<SignupLinkView>> SaveAsync(SignupLinkEntity link, string action, CancellationToken token)
    {
        await WriteAsync(link, action, token);
        await db.SaveChangesAsync(token);
        cache.Remove(SignupService.AvailabilityKey(link.TenantId));
        return Result<SignupLinkView>.Success(View(link, await db.SignupRequests.CountAsync(item => item.LinkId == link.Id && item.Status == SignupStatus.Pending, token)));
    }

    private Task WriteAsync(SignupLinkEntity link, string action, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action, "signup_link", link.Id.ToString("D"), clock.GetUtcNow()), token);

    private IDataProtector Protector => protection.CreateProtector("SipatOnline.Signup.LinkKey");

    private void SetKey(SignupLinkEntity link)
    {
        var key = SignupKey.Generate();
        link.KeyHash = SignupKey.Hash(key);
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
        Text(link.Registration), Text(link.Email), Text(link.Phone), Text(link.Picture), link.CreatedAt, link.Misses, link.Misses >= SignupLinkEntity.MissLimit(link.MaxPeople), link.Instant);

    private static Result<SignupLinkView> Failure(string code, string message) => Result<SignupLinkView>.Failure(new DomainError(code, message));
}
