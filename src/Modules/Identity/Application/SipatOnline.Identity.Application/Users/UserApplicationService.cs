using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

public sealed class UserApplicationService(
    ITenantContext tenantContext,
    ICurrentActor currentActor,
    ICompanyReach companyReach,
    IUserAccountStore accountStore,
    IUserSignInService signInService,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail auditTrail,
    IValidator<ProvisionUserRequest> provisionUserValidator,
    IValidator<ListUsersRequest> listUsersValidator,
    TimeProvider timeProvider)
{
    public async Task<Result<UserAccountPage>> ListAsync(
        ListUsersRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await listUsersValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var failure = validation.Errors[0];
            return Result<UserAccountPage>.Failure(
                new DomainError(failure.ErrorCode, failure.ErrorMessage));
        }

        // every account of the company, whoever it is: only for who reaches all of it
        if (!(await companyReach.CurrentAsync(cancellationToken)).WholeCompany)
        {
            return Result<UserAccountPage>.Failure(
                new DomainError("identity.forbidden", "Você não tem permissão para consultar usuários."));
        }

        var tenantId = GetCurrentTenantId();
        if (!tenantId.IsSuccess)
        {
            return Result<UserAccountPage>.Failure(tenantId.Error);
        }

        var page = await accountStore.ListAsync(
            tenantId.Value,
            request.Offset,
            request.Limit,
            cancellationToken);
        return Result<UserAccountPage>.Success(page);
    }

    public const int MaximumParticipantPageSize = 1000;

    /// <summary>How the history of a company writes that someone started administrating it.</summary>
    public const string LevelGiven = "identity.user.promoted_to_admin";

    public async Task<Result<UserAccountPage>> ListParticipantsAsync(
        ListUsersRequest request,
        CancellationToken cancellationToken)
    {
        // the overview and the collaborators page read everyone: with 100 a page, 5000 people were 50 calls in a row
        if (request.Offset < 0 || request.Limit is < 1 or > MaximumParticipantPageSize)
        {
            return Result<UserAccountPage>.Failure(
                new DomainError(
                    "identity.invalid_page",
                    $"A paginação deve ter deslocamento não negativo e limite entre 1 e {MaximumParticipantPageSize}."));
        }

        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages)
        {
            return Result<UserAccountPage>.Failure(
                new DomainError("identity.forbidden", "Você não tem permissão para consultar participantes."));
        }

        var tenantId = GetCurrentTenantId();
        if (!tenantId.IsSuccess)
        {
            return Result<UserAccountPage>.Failure(tenantId.Error);
        }

        var page = await accountStore.ListParticipantsAsync(
            tenantId.Value,
            request.Offset,
            request.Limit,
            reach.Narrow(PeopleScope.Asked(request.UnitId, request.Unplaced)),
            cancellationToken);
        return Result<UserAccountPage>.Success(page);
    }

    public async Task<Result<User>> ProvisionAsync(
        ProvisionUserRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await provisionUserValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var failure = validation.Errors[0];
            return Result<User>.Failure(new DomainError(failure.ErrorCode, failure.ErrorMessage));
        }

        var tenantId = tenantContext.CurrentTenantId;
        if (tenantId is null || tenantId.Value.IsEmpty)
        {
            return Result<User>.Failure(
                new DomainError("tenant.context.required", "Não foi possível identificar a empresa."));
        }

        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.WholeCompany)
        {
            return Result<User>.Failure(
                new DomainError("identity.forbidden", "Você não tem permissão para cadastrar usuários."));
        }

        if (reach.Level != CompanyLevel.Operation && request.Role != PlatformRoles.Participant)
        {
            return Result<User>.Failure(
                new DomainError(
                    "identity.role.assignment_forbidden",
                    "Só a SIPAT Online escolhe os administradores da empresa."));
        }

        var userResult = User.Create(
            tenantId.Value,
            request.LoginIdentifier,
            request.DisplayName,
            timeProvider.GetUtcNow());
        if (!userResult.IsSuccess)
        {
            return Result<User>.Failure(userResult.Error);
        }

        var actorId = currentActor.UserId;
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Result<User>.Failure(
                new DomainError("identity.actor.required", "Não foi possível identificar o administrador."));
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var createResult = await accountStore.CreateAsync(
            userResult.Value,
            request.InitialPassword,
            request.Role,
            cancellationToken);
        if (!createResult.IsSuccess)
        {
            return createResult;
        }

        await auditTrail.WriteAsync(
            new AuditRecord(
                actorId,
                tenantId.Value,
                "identity.user.provisioned",
                "user",
                createResult.Value.Id.Value.ToString("D"),
                timeProvider.GetUtcNow()),
            cancellationToken);
        if (request.Role == PlatformRoles.ClientAdmin)
        {
            await auditTrail.WriteAsync(
                new AuditRecord(
                    actorId,
                    tenantId.Value,
                    LevelGiven,
                    "user",
                    createResult.Value.Id.Value.ToString("D"),
                    timeProvider.GetUtcNow()),
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return createResult;
    }

    public async Task<Result<User>> RenameAsync(
        UserId userId,
        string? displayName,
        CancellationToken cancellationToken)
    {
        var found = await FindAsync(userId, AccountPower.Record, cancellationToken);
        if (!found.IsSuccess)
        {
            return Result<User>.Failure(found.Error);
        }

        var (user, tenantId, _) = found.Value;
        var renameResult = user.Rename(displayName);
        if (!renameResult.IsSuccess)
        {
            return Result<User>.Failure(renameResult.Error);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        return await UpdateWithAuditAsync(
            user,
            tenantId,
            "identity.user.renamed",
            transaction,
            cancellationToken);
    }

    public async Task<Result<User>> ChangeActiveStatusAsync(
        UserId userId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var found = await FindAsync(userId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess)
        {
            return Result<User>.Failure(found.Error);
        }

        var (user, tenantId, level) = found.Value;
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (level == CompanyLevel.Administrator && !isActive &&
            !await accountStore.OthersAdministerAsync(tenantId, userId, cancellationToken))
        {
            return Result<User>.Failure(
                new DomainError(
                    "identity.admin.last",
                    "A empresa ficaria sem nenhum administrador ativo. Escolha outro administrador antes."));
        }

        if (isActive)
        {
            user.Reactivate();
        }
        else
        {
            user.Deactivate();
        }

        return await UpdateWithAuditAsync(
            user,
            tenantId,
            isActive ? "identity.user.activated" : "identity.user.deactivated",
            transaction,
            cancellationToken);
    }

    public async Task<Result<bool>> SignInAsync(
        string? loginIdentifier,
        string? password,
        CancellationToken cancellationToken)
    {
        var tenantId = GetCurrentTenantId();
        if (!tenantId.IsSuccess || string.IsNullOrWhiteSpace(loginIdentifier) || string.IsNullOrEmpty(password))
        {
            return Result<bool>.Success(false);
        }

        return await signInService.SignInAsync(
            tenantId.Value,
            loginIdentifier,
            password,
            cancellationToken);
    }

    public Task SignOutAsync(CancellationToken cancellationToken) =>
        signInService.SignOutAsync(cancellationToken);

    private sealed record Found(User User, TenantId TenantId, CompanyLevel Level);

    /// <summary>The account, when whoever asks may do what they need about it: not found when it is out of reach, refused when it is above.</summary>
    private async Task<Result<Found>> FindAsync(UserId userId, AccountPower need, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages)
        {
            return Result<Found>.Failure(
                new DomainError("identity.forbidden", "Você não tem permissão para alterar usuários."));
        }

        var tenantId = GetCurrentTenantId();
        if (!tenantId.IsSuccess)
        {
            return Result<Found>.Failure(tenantId.Error);
        }

        var user = await accountStore.FindAsync(tenantId.Value, userId, cancellationToken);
        var standing = user is null ? null : await accountStore.StandingAsync(tenantId.Value, userId, cancellationToken);
        var self = Guid.TryParse(currentActor.UserId, out var actorId) && actorId == userId.Value;
        var power = standing is null ? AccountPower.None : reach.Over(standing.Level, standing.UnitId, self);
        if (user is null || standing is null || power == AccountPower.None)
        {
            return Result<Found>.Failure(
                new DomainError("user.not_found", "O usuário não foi encontrado."));
        }

        if (power < need)
        {
            return Result<Found>.Failure(
                self ? new DomainError("identity.self", "Você não pode mudar o seu próprio acesso.")
                    : new DomainError("identity.forbidden", standing.Level == CompanyLevel.Administrator
                        ? "Só a SIPAT Online muda a conta de um administrador da empresa."
                        : "Quem cuida de um coordenador é o administrador da empresa."));
        }

        return Result<Found>.Success(new Found(user, tenantId.Value, standing.Level));
    }

    private async Task<Result<User>> UpdateWithAuditAsync(
        User user,
        TenantId tenantId,
        string action,
        IApplicationTransaction transaction,
        CancellationToken cancellationToken)
    {
        var actorId = currentActor.UserId;
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Result<User>.Failure(
                new DomainError("identity.actor.required", "Não foi possível identificar o administrador."));
        }

        var updateResult = await accountStore.UpdateAsync(user, cancellationToken);
        if (!updateResult.IsSuccess)
        {
            return updateResult;
        }

        await auditTrail.WriteAsync(
            new AuditRecord(
                actorId,
                tenantId,
                action,
                "user",
                user.Id.Value.ToString("D"),
                timeProvider.GetUtcNow()),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updateResult;
    }

    private Result<TenantId> GetCurrentTenantId()
    {
        var tenantId = tenantContext.CurrentTenantId;
        return tenantId is { IsEmpty: false }
            ? Result<TenantId>.Success(tenantId.Value)
            : Result<TenantId>.Failure(
                new DomainError("tenant.context.required", "Não foi possível identificar a empresa."));
    }
}
