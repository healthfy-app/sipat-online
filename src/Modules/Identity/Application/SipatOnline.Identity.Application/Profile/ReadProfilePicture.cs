using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// The picture of a person of the company of the request; none when there is none or it is of another company. The
/// operation, which moderates every company, reads it by the person alone: an image cannot say which company it is of.
/// </summary>
public sealed class ReadProfilePicture(ICurrentActor actor, ITenantContext tenantContext, IProfileQueries queries)
    : IUseCase<ReadProfilePictureQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(ReadProfilePictureQuery query, CancellationToken cancellationToken)
    {
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        var tenant = tenantContext.CurrentTenantId?.Value;
        if (!operation && tenant is null) return Result<byte[]>.Failure(ProfileErrors.NoPicture);
        return await queries.PictureAsync(query.UserId, operation ? null : tenant, cancellationToken) is { } picture
            ? Result<byte[]>.Success(picture)
            : Result<byte[]>.Failure(ProfileErrors.NoPicture);
    }
}
