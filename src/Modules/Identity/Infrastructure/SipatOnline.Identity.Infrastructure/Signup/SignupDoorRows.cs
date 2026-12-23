using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>
/// The row of the login page's door (<see cref="SignupDoor"/>). A company's door is not in the table until someone uses
/// or changes it: until then it is open, with the settings every company starts with.
/// </summary>
internal static class SignupDoorRows
{
    private static readonly DateTimeOffset NoEnd = new(9999, 12, 31, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The door as a company has it before anyone used or changed it: not in the table yet, so without an id. It has no key:
    /// what is kept in its place is drawn, and nobody ever sees it.
    /// </summary>
    public static SignupLinkEntity Untouched(TenantId tenant, DateTimeOffset now) => new()
    {
        Id = Guid.Empty,
        TenantId = tenant.Value,
        Name = SignupDoor.Name,
        AtLogin = true,
        KeyHash = SignupKey.Hash(SignupKey.Generate()),
        KeyChangedAt = now,
        Gate = SignupGate.Approval,
        MaxPeople = int.MaxValue,
        ExpiresAt = NoEnd,
        Registration = SignupField.Required,
        Picture = SignupField.Optional,
        CreatedAt = now
    };

    /// <summary>The door of a company, read only. One that nobody used or changed yet is not in the table, and is open.</summary>
    public static async Task<SignupLinkEntity> ReadAsync(PlatformDbContext db, TenantId tenant, DateTimeOffset now, CancellationToken token) =>
        await db.SignupLinks.AsNoTracking().OfCompany(tenant.Value).SingleOrDefaultAsync(item => item.AtLogin, token) ?? Untouched(tenant, now);

    /// <summary>Puts the door of a company in the table, if it is not there yet. Nothing else may be waiting to be saved.</summary>
    public static async Task KeepAsync(PlatformDbContext db, TenantId tenant, DateTimeOffset now, CancellationToken token)
    {
        if (await db.SignupLinks.OfCompany(tenant.Value).AnyAsync(item => item.AtLogin, token)) return;
        var door = Untouched(tenant, now);
        door.Id = Guid.NewGuid();
        db.SignupLinks.Add(door);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // someone else came to it at the same moment: it is there
        }

        db.ChangeTracker.Clear();
    }
}
