using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>Turns who signed up into a participant of the company. Never anything but a participant, whatever was sent.</summary>
public sealed class SignupAccounts(PlatformDbContext db, UserManager<PlatformIdentityUser> users)
{
    private const string LoginFallback = "participante";

    /// <summary>A login made from the name that nobody of the company, and nobody waiting, has: maria.souza, maria.souza2.</summary>
    public async Task<LoginIdentifier> FreeLoginAsync(Guid tenant, string name, CancellationToken token)
    {
        var candidate = ProfileText.LoginCandidate(name);
        var stem = candidate.Length == 0 ? LoginFallback : candidate;
        var prefix = LoginIdentifier.Create(stem).Value.NormalizedValue;
        var taken = await LoginsTakenAsync(tenant, prefix, token);
        for (var suffix = 1; ; suffix++)
        {
            var login = LoginIdentifier.Create(suffix == 1 ? stem : stem + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture)).Value;
            if (!taken.Contains(login.NormalizedValue)) return login;
        }
    }

    /// <summary>The logins that start so, of the people of the company and of who waits for it.</summary>
    public async Task<ISet<string>> LoginsTakenAsync(Guid tenant, string prefix, CancellationToken token)
    {
        var taken = (await db.Users.AsNoTracking().Where(user => user.TenantId == tenant && user.NormalizedEmployeeIdentifier.StartsWith(prefix))
            .Select(user => user.NormalizedEmployeeIdentifier).ToListAsync(token)).ToHashSet(StringComparer.Ordinal);
        taken.UnionWith(await db.SignupRequests.AsNoTracking()
            .Where(request => request.TenantId == tenant && request.Status == SignupStatus.Pending && request.NormalizedLogin.StartsWith(prefix))
            .Select(request => request.NormalizedLogin).ToListAsync(token));
        return taken;
    }

    public Task<Guid> ParticipantRoleAsync(CancellationToken token) =>
        db.Roles.AsNoTracking().Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant()).Select(role => role.Id).SingleAsync(token);

    /// <summary>Adds the account to what will be saved, with what <c>UserManager.CreateAsync</c> would fill in.</summary>
    public PlatformIdentityUser Add(Guid tenant, Guid participantRole, LoginIdentifier login, string name, string passwordHash, DateTimeOffset now,
        string? registration, string? email, string? phone, Guid? unitId, Guid? sectorId)
    {
        var id = Guid.NewGuid();
        var account = new PlatformIdentityUser
        {
            Id = id,
            UserName = $"account-{id:N}",
            TenantId = tenant,
            EmployeeIdentifier = login.Value,
            NormalizedEmployeeIdentifier = login.NormalizedValue,
            DisplayName = name,
            CreatedAt = now,
            IsActive = true,
            RegistrationNumber = registration,
            Email = email,
            Phone = phone,
            UnitId = unitId,
            SectorId = sectorId,
            PasswordHash = passwordHash,
            SecurityStamp = Convert.ToHexString(RandomNumberGenerator.GetBytes(20)),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = users.SupportsUserLockout && users.Options.Lockout.AllowedForNewUsers
        };
        account.NormalizedUserName = users.NormalizeName(account.UserName);
        account.NormalizedEmail = users.NormalizeEmail(email);
        db.Users.Add(account);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = participantRole });
        return account;
    }

    public void AddPicture(PlatformIdentityUser account, byte[] picture, string version, DateTimeOffset now) =>
        db.UserPictures.Add(new UserPictureEntity { UserId = account.Id, TenantId = account.TenantId, Data = picture, Version = version, UpdatedAt = now });

    public static string PictureVersion(byte[] picture) => SignupPicture.Version(picture);
}
