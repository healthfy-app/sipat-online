using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The steps of saving a request, inside the transaction the use case holds. The accounts are made as the desk makes them (<see cref="SignupAccounts"/>).</summary>
public sealed class EfSignupEntryStore(PlatformDbContext db, SignupAccounts accounts, ICompanySeats seats) : ISignupEntryStore
{
    public async Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var miss = missed ? 1 : 0;
        return await db.SignupLinks
            .Where(item => item.Id == linkId && item.KeyHash == keyHash && item.IsOpen && item.ExpiresAt > now && item.UsedCount < item.MaxPeople)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.UsedCount, item => item.UsedCount + 1).SetProperty(item => item.Misses, item => item.Misses + miss),
                cancellationToken) > 0;
    }

    public async Task<SignupDoorLine> DoorLineAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken)
    {
        var maxPeople = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant.Value).Select(item => item.MaxPeople).SingleAsync(cancellationToken);
        var waiting = await db.SignupRequests.CountAsync(item => item.LinkId == linkId && item.Status == SignupStatus.Pending, cancellationToken);
        return new SignupDoorLine(waiting, maxPeople);
    }

    public async Task<ISet<string>> LoginsTakenAsync(TenantId tenant, string prefix, CancellationToken cancellationToken)
    {
        var taken = (await db.Users.AsNoTracking().OfCompany(tenant.Value).Where(user => user.NormalizedEmployeeIdentifier.StartsWith(prefix))
            .Select(user => user.NormalizedEmployeeIdentifier).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
        taken.UnionWith(await db.SignupRequests.AsNoTracking()
            .OfCompany(tenant.Value).Where(request => request.Status == SignupStatus.Pending && request.NormalizedLogin.StartsWith(prefix))
            .Select(request => request.NormalizedLogin).ToListAsync(cancellationToken));
        return taken;
    }

    public Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken) =>
        db.SignupLinks.AsNoTracking().Where(item => item.Id == linkId).Select(item => new SignupLinkMisses(item.Misses, item.MaxPeople)).SingleAsync(cancellationToken);

    public async Task<bool> HasSeatAsync(TenantId tenant, CancellationToken cancellationToken) =>
        await seats.RefusalAsync(tenant.Value, 1, told: true, cancellationToken) is null;

    public async Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.SignupRoster.Where(item => item.Id == rosterLineId && item.UserId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.UserId, accountId).SetProperty(item => item.ClaimedAt, now), cancellationToken) == 1;

    public async Task<Result<Done>> SaveAsync(SignupRequestRecord request, NewSignupAccount? account, CancellationToken cancellationToken)
    {
        if (account is not null) accounts.Add(account, await accounts.ParticipantRoleAsync(cancellationToken));
        db.SignupRequests.Add(Entity(request));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return exception.IsUniqueViolation(SignupRequestEntityConfiguration.ReceiptIndex) ? SignupErrors.ReceiptTaken : SignupErrors.LoginTaken;
        }

        // wherever someone is, their sector is one of their unit's
        if (account is not null) await PlacedSectorLinks.LinkPlacedAsync(db, request.TenantId.Value, cancellationToken);
        return Done.Success;
    }

    private static SignupRequestEntity Entity(SignupRequestRecord request)
    {
        var entity = new SignupRequestEntity
        {
            Id = request.Id,
            TenantId = request.TenantId.Value,
            LinkId = request.LinkId,
            LinkName = request.LinkName,
            Status = request.Status,
            ReceiptHash = request.ReceiptHash,
            CreatedAt = request.CreatedAt,
            DecidedAt = request.DecidedAt,
            UserId = request.UserId
        };
        if (request.Waiting is not { } waiting) return entity;
        entity.Name = waiting.Name;
        entity.NameKey = waiting.NameKey;
        entity.RegistrationNumber = waiting.RegistrationNumber;
        entity.Email = waiting.Email;
        entity.Phone = waiting.Phone;
        entity.UnitId = waiting.UnitId;
        entity.SectorId = waiting.SectorId;
        entity.Login = waiting.Login;
        entity.NormalizedLogin = waiting.NormalizedLogin;
        entity.LoginGenerated = waiting.LoginGenerated;
        entity.PasswordHash = waiting.PasswordHash;
        entity.Picture = waiting.Picture;
        entity.PictureVersion = waiting.PictureVersion;
        return entity;
    }
}
