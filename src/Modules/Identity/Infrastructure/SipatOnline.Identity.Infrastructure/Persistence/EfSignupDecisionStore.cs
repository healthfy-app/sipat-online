using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupDecisionStore(PlatformDbContext db, SignupAccounts accounts) : ISignupDecisionStore
{
    public async Task<IReadOnlyList<SignupDeskRequest>> HoldAsync(TenantId tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var chosen = ids.ToArray();
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM signup."SignupRequests" WHERE "TenantId" = {tenant.Value} AND "Id" = ANY({chosen}) ORDER BY "Id" FOR UPDATE""", cancellationToken);
        var held = await SignupRequestScope.Pending(db, tenant, scope).AsNoTracking().Where(item => chosen.Contains(item.Id))
            .OrderBy(item => item.CreatedAt).ToListAsync(cancellationToken);
        return held.Select(SignupRequestRows.ToDesk).ToArray();
    }

    public async Task<bool> AdmitAsync(
        TenantId tenant, IReadOnlyList<SignupAdmission> admitted, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var participantRole = await accounts.ParticipantRoleAsync(cancellationToken);
        foreach (var (_, account) in admitted) accounts.Add(account, participantRole);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return false;
        }

        // wherever someone is, their sector is one of their unit's
        await PlacedSectorLinks.LinkPlacedAsync(db, tenant.Value, cancellationToken);
        var requests = admitted.Select(item => item.RequestId).ToArray();
        var people = admitted.Select(item => item.Account.Person.Account.Id.Value).ToArray();
        // which account each request became, and the lines of the HR list they were on: one command each, however many come in
        await db.Database.ExecuteSqlAsync($"""
            UPDATE signup."SignupRequests" AS request SET "UserId" = entered."UserId"
            FROM unnest({requests}, {people}) AS entered ("RequestId", "UserId")
            WHERE request."TenantId" = {tenant.Value} AND request."Id" = entered."RequestId"
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            UPDATE signup."SignupRoster" AS line SET "UserId" = person."Id", "ClaimedAt" = {now}
            FROM identity."Users" AS person
            WHERE person."Id" = ANY({people}) AND line."TenantId" = {tenant.Value} AND line."UserId" IS NULL
                AND line."RegistrationNumber" = person."RegistrationNumber"
            """, cancellationToken);
        await DecideAsync(tenant, requests, SignupStatus.Approved, decidedBy, now, cancellationToken);
        return true;
    }

    public Task RefuseAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken) =>
        DecideAsync(tenant, requestIds, SignupStatus.Refused, decidedBy, now, cancellationToken);

    public Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken) =>
        db.SignupLinks.Where(link => link.Id == linkId)
            .ExecuteUpdateAsync(set => set.SetProperty(link => link.UsedCount, link => link.UsedCount > count ? link.UsedCount - count : 0), cancellationToken);

    public Task UnplaceAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken)
    {
        var chosen = requestIds.ToArray();
        return db.SignupRequests.OfCompany(tenant.Value).Where(item => chosen.Contains(item.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.UnitId, (Guid?)null).SetProperty(item => item.SectorId, (Guid?)null), cancellationToken);
    }

    /// <summary>Decides the requests: what identifies the person is taken out of them.</summary>
    private Task DecideAsync(
        TenantId tenant, IReadOnlyCollection<Guid> requestIds, SignupStatus status, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var chosen = requestIds.ToArray();
        return db.SignupRequests.OfCompany(tenant.Value).Where(item => chosen.Contains(item.Id)).ExecuteUpdateAsync(set =>
        {
            SignupRequestRows.Forget(set);
            set.SetProperty(item => item.Status, status).SetProperty(item => item.DecidedAt, now).SetProperty(item => item.DecidedBy, decidedBy);
        }, cancellationToken);
    }
}
