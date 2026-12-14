using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>An operator gives someone else the same access to the whole platform, and the history says who did it.</summary>
public sealed class CreatePlatformOperator(
    PlatformOperatorCheck operation,
    IPlatformOperatorStore operators,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail audit,
    TimeProvider clock) : IUseCase<CreatePlatformOperatorCommand, PlatformOperator>
{
    public async Task<Result<PlatformOperator>> HandleAsync(CreatePlatformOperatorCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return Result<PlatformOperator>.Failure(PlatformOperatorErrors.Forbidden);
        if (string.IsNullOrWhiteSpace(operation.ActorId)) return Result<PlatformOperator>.Failure(PlatformDirectoryErrors.ActorRequired);

        var login = LoginIdentifier.Create(command.LoginIdentifier);
        if (!login.IsSuccess) return Result<PlatformOperator>.Failure(login.Error);
        var name = DisplayName.Create(command.DisplayName);
        if (!name.IsSuccess) return Result<PlatformOperator>.Failure(name.Error);
        if (string.IsNullOrEmpty(command.InitialPassword)) return Result<PlatformOperator>.Failure(PlatformOperatorErrors.PasswordRequired);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var created = await operators.AddAsync(
            new PlatformOperator(Guid.NewGuid(), login.Value.Value, name.Value.Value, IsActive: true, clock.GetUtcNow()),
            command.InitialPassword, cancellationToken);
        if (!created.IsSuccess) return created;

        await audit.WriteAsync(new AuditRecord(operation.ActorId, null, UserAuditActions.OperatorCreated, "user",
            created.Value.Id.ToString("D"), clock.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return created;
    }
}
