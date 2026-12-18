using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Who signed in to the company of the request, and how far they reach in it. A level given or taken since they signed in
/// is written to the session at once, so what this answer says they may do, they may.
/// </summary>
public sealed class GetSession(
    ICurrentActor actor,
    ITenantContext tenantContext,
    ISessionQueries queries,
    IUserSignInService sessions,
    IVideoStorageOrigin videoStorage) : IUseCase<GetSessionQuery, IdentitySession>
{
    public async Task<Result<IdentitySession>> HandleAsync(GetSessionQuery query, CancellationToken cancellationToken)
    {
        var account = Guid.TryParse(actor.UserId, out var userId) ? await queries.AccountAsync(userId, cancellationToken) : null;
        if (account is not { IsActive: true, TenantId: { } company } || tenantContext.CurrentTenantId?.Value != company)
            return Result<IdentitySession>.Failure(IdentityErrors.NotSignedIn);

        var administrator = account.Roles.Contains(PlatformRoles.ClientAdmin);
        IReadOnlyList<CoordinatedUnit> units = administrator ? [] : await queries.UnitsAsync(new TenantId(company), account.Id, cancellationToken);
        var reach = administrator ? CompanyReach.Administrator : CompanyReach.Coordinator(units.Select(unit => unit.Id));
        if (actor.IsInRole(PlatformRoles.ClientAdmin) != (reach.Level == CompanyLevel.Administrator) ||
            actor.IsInRole(PlatformRoles.Coordinator) != (reach.Level == CompanyLevel.Coordinator))
            await sessions.RefreshAsync(cancellationToken);

        return Result<IdentitySession>.Success(new IdentitySession(
            account.Id,
            account.LoginIdentifier,
            account.DisplayName,
            reach,
            units,
            Learns: account.Roles.Contains(PlatformRoles.Participant),
            videoStorage.Origin,
            account.Roles,
            Resells: account.Roles.Contains(PlatformRoles.PartnerManager)));
    }
}
