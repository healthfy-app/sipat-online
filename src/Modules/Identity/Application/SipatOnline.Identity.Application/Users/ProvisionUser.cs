using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// A new account in the company, made by whoever administrates the whole of it. Only the operation makes an
/// administrator; someone who arrives while a SIPAT is live starts with its days already there.
/// </summary>
public sealed class ProvisionUser(
    UserAccess access,
    IValidator<ProvisionUserRequest> validator,
    IUserAccountStore store,
    UserJournal journal,
    IParticipantArrival arrival,
    TimeProvider clock) : IUseCase<ProvisionUserRequest, User>
{
    public async Task<Result<User>> HandleAsync(ProvisionUserRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return Result<User>.Failure(IdentityErrors.Invalid(validation));
        var company = access.Company();
        if (!company.IsSuccess) return Result<User>.Failure(company.Error);
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.WholeCompany) return Result<User>.Failure(IdentityErrors.CannotProvision);
        if (reach.Level != CompanyLevel.Operation && request.Role != PlatformRoles.Participant && !(reach.ForPartner && request.Role == PlatformRoles.ClientAdmin))
            return Result<User>.Failure(IdentityErrors.OnlyOperationAppoints);
        var user = User.Create(company.Value, request.LoginIdentifier, request.DisplayName, clock.GetUtcNow());
        if (!user.IsSuccess) return Result<User>.Failure(user.Error);
        var actor = access.Actor();
        if (!actor.IsSuccess) return Result<User>.Failure(actor.Error);

        return await CreateAsync(user.Value, request, actor.Value, cancellationToken);
    }

    /// <summary>
    /// The account, its lines in the history and the days of the trainings already live, in one transaction: all of it
    /// stays, or none does.
    /// </summary>
    private async Task<Result<User>> CreateAsync(User user, ProvisionUserRequest request, string actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await journal.BeginAsync(cancellationToken);
        var created = await store.CreateAsync(user, request.InitialPassword, request.Role, cancellationToken);
        if (!created.IsSuccess) return created;
        var userId = created.Value.Id.Value;
        await journal.WriteAsync(actorId, user.TenantId, UserAuditActions.Provisioned, userId, cancellationToken);
        if (request.Role == PlatformRoles.ClientAdmin)
            await journal.WriteAsync(actorId, user.TenantId, UserAuditActions.LevelGiven, userId, cancellationToken);
        // someone who arrives while a training is live starts with its days already there
        await arrival.ArrivedAsync(user.TenantId, created.Value.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return created;
    }
}
