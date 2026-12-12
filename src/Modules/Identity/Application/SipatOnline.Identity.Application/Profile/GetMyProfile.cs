using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>The profile of whoever is signed in. It is the person's own, whatever else of the platform the company has on.</summary>
public sealed class GetMyProfile(ICurrentActor actor, IProfileQueries queries) : IUseCase<GetMyProfileQuery, MyProfile>
{
    public async Task<Result<MyProfile>> HandleAsync(GetMyProfileQuery query, CancellationToken cancellationToken) =>
        Guid.TryParse(actor.UserId, out var userId) && await queries.MineAsync(userId, cancellationToken) is { } mine
            ? Result<MyProfile>.Success(mine)
            : Result<MyProfile>.Failure(IdentityErrors.NotSignedIn);
}
