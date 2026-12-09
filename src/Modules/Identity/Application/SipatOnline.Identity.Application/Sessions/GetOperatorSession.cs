using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>The operator of SIPAT Online who signed in. They reach every company, coordinate no unit and take no training.</summary>
public sealed class GetOperatorSession(ICurrentActor actor, ISessionQueries queries, IVideoStorageOrigin videoStorage)
    : IUseCase<GetOperatorSessionQuery, IdentitySession>
{
    public async Task<Result<IdentitySession>> HandleAsync(GetOperatorSessionQuery query, CancellationToken cancellationToken)
    {
        var account = Guid.TryParse(actor.UserId, out var userId) ? await queries.AccountAsync(userId, cancellationToken) : null;
        if (account is not { IsActive: true, TenantId: null } || !account.Roles.Contains(PlatformRoles.PlatformOperator))
            return Result<IdentitySession>.Failure(IdentityErrors.NotSignedIn);

        return Result<IdentitySession>.Success(new IdentitySession(
            account.Id,
            account.LoginIdentifier,
            account.DisplayName,
            CompanyReach.Operation,
            [],
            Learns: false,
            videoStorage.Origin,
            [PlatformRoles.PlatformOperator]));
    }
}
