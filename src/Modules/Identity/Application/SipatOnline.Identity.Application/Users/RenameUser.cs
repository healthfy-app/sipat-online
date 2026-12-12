using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Corrects the name on someone's record.</summary>
public sealed class RenameUser(ManagedUsers users, UserJournal journal) : IUseCase<RenameUserCommand, User>
{
    public async Task<Result<User>> HandleAsync(RenameUserCommand command, CancellationToken cancellationToken)
    {
        var found = await users.FindAsync(new UserId(command.UserId), AccountPower.Record, cancellationToken);
        if (!found.IsSuccess) return Result<User>.Failure(found.Error);
        var renamed = found.Value.User.Rename(command.DisplayName);
        if (!renamed.IsSuccess) return renamed;
        await using var transaction = await journal.BeginAsync(cancellationToken);
        return await users.SaveAsync(found.Value, UserAuditActions.Renamed, transaction, cancellationToken);
    }
}
