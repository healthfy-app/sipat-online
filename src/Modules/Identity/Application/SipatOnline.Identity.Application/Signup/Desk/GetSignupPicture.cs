using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// The picture of someone waiting, only for who decides about them. The operation, which works in every company, reads
/// it by the request alone: an image cannot say which company it is of.
/// </summary>
public sealed class GetSignupPicture(ICompanyReach companyReach, ITenantContext tenantContext, ISignupQueueQueries queue) : IUseCase<GetSignupPictureQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(GetSignupPictureQuery query, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        var operation = reach.Level == CompanyLevel.Operation;
        var tenant = tenantContext.CurrentTenantId?.Value;
        if (!reach.Manages || (!operation && tenant is null)) return Result<byte[]>.Failure(SignupDeskErrors.Decided);
        var picture = await queue.PictureAsync(query.RequestId, operation ? null : tenant, reach.Narrow(PeopleScope.Everyone), cancellationToken);
        return picture is null ? Result<byte[]>.Failure(SignupDeskErrors.Decided) : Result<byte[]>.Success(picture);
    }
}
