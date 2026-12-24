using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>An operator gives someone else the same access to the whole platform, and the history says who did it.</summary>
public sealed class CreatePlatformOperator(
    PlatformOperatorCheck operation,
    IPlatformOperatorStore operators,
    AuditedChange audited,
    AuditLines lines,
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

        return await audited.RunAsync(
            token => operators.AddAsync(
                new PlatformOperator(Guid.NewGuid(), login.Value.Value, name.Value.Value, IsActive: true, clock.GetUtcNow()),
                command.InitialPassword, token),
            // the operators are of no company
            created => lines.Account(null, UserAuditActions.OperatorCreated, created.Id),
            cancellationToken);
    }
}
