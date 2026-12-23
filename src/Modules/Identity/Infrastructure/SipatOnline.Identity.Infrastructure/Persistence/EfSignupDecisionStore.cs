using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The requests found stay tracked until they are saved.</summary>
public sealed class EfSignupDecisionStore(PlatformDbContext db, SignupAccounts accounts) : ISignupDecisionStore
{
    private readonly Dictionary<Guid, SignupRequestEntity> tracked = [];
    private Guid? participantRole;

    public async Task LockAsync(Guid tenant, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var chosen = ids.ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM signup."SignupRequests" WHERE "TenantId" = {tenant} AND "Id" = ANY({chosen}) ORDER BY "Id" FOR UPDATE""", cancellationToken);
    }

    public async Task<IReadOnlyList<SignupDeskRequest>> PendingAsync(Guid tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var chosen = ids.ToArray();
        var rows = await SignupRequestScope.Pending(db, tenant, scope).Where(item => chosen.Contains(item.Id)).OrderBy(item => item.CreatedAt).ToListAsync(cancellationToken);
        foreach (var row in rows) tracked[row.Id] = row;
        return rows.Select(SignupRequestRows.ToDesk).ToArray();
    }

    public async Task<SignupTaken> TakenAsync(Guid tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken)
    {
        var (loginList, registrationList) = (logins.ToArray(), registrations.ToArray());
        var takenLogins = await db.Users.OfCompany(tenant).Where(user => loginList.Contains(user.NormalizedEmployeeIdentifier))
            .Select(user => user.NormalizedEmployeeIdentifier).ToListAsync(cancellationToken);
        var takenRegistrations = await db.Users.OfCompany(tenant).Where(user => user.RegistrationNumber != null && registrationList.Contains(user.RegistrationNumber))
            .Select(user => user.RegistrationNumber!).ToListAsync(cancellationToken);
        return new SignupTaken(takenLogins.ToHashSet(StringComparer.Ordinal), takenRegistrations.ToHashSet(StringComparer.Ordinal));
    }

    public async Task<Guid> AdmitAsync(NewSignupAccount account, string? pictureVersion, CancellationToken cancellationToken)
    {
        participantRole ??= await accounts.ParticipantRoleAsync(cancellationToken);
        var added = accounts.Add(account.TenantId, participantRole.Value, account.Login, account.Name, account.PasswordHash, account.CreatedAt, account.RegistrationNumber,
            account.Email, account.Phone, account.UnitId, account.SectorId);
        if (account.Picture is { } picture) accounts.AddPicture(added, picture, pictureVersion!, account.CreatedAt);
        if (account.RegistrationNumber is { } registration)
            await db.SignupRoster.OfCompany(account.TenantId).Where(line => line.RegistrationNumber == registration && line.UserId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(line => line.UserId, added.Id).SetProperty(line => line.ClaimedAt, account.CreatedAt), cancellationToken);
        return added.Id;
    }

    public void Decide(Guid requestId, SignupStatus status, Guid? userId, Guid? decidedBy, DateTimeOffset now)
    {
        var row = tracked[requestId];
        SignupRequestRows.Forget(row);
        row.Status = status;
        row.DecidedAt = now;
        row.DecidedBy = decidedBy;
        row.UserId = userId;
    }

    public void Unplace(Guid requestId)
    {
        var row = tracked[requestId];
        row.UnitId = null;
        row.SectorId = null;
    }

    public Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken) =>
        db.SignupLinks.Where(link => link.Id == linkId)
            .ExecuteUpdateAsync(set => set.SetProperty(link => link.UsedCount, link => link.UsedCount > count ? link.UsedCount - count : 0), cancellationToken);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
        finally
        {
            db.ChangeTracker.Clear();
            tracked.Clear();
        }
    }
}
