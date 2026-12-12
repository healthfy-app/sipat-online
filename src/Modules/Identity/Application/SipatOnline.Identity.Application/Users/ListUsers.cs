using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Every account of the company, whoever it is: only for who reaches all of it.</summary>
public sealed class ListUsers(UserAccess access, IValidator<ListUsersRequest> validator, IUserAccountStore store)
    : IUseCase<ListUsersRequest, UserAccountPage>
{
    public async Task<Result<UserAccountPage>> HandleAsync(ListUsersRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return Result<UserAccountPage>.Failure(IdentityErrors.Invalid(validation));
        if (!(await access.ReachAsync(cancellationToken)).WholeCompany)
            return Result<UserAccountPage>.Failure(IdentityErrors.CannotListUsers);
        var company = access.Company();
        if (!company.IsSuccess) return Result<UserAccountPage>.Failure(company.Error);
        return Result<UserAccountPage>.Success(
            await store.ListAsync(company.Value, request.Offset, request.Limit, cancellationToken));
    }
}
