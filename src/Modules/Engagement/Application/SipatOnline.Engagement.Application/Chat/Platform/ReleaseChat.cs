using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The case is over: what was preserved in the company goes back to the normal time and is then deleted.</summary>
public sealed class ReleaseChat(ChatOperation operation, IChatArchive archive, IApplicationUnitOfWork unitOfWork, ChatAudit audit, ChatOptions options,
    TimeProvider clock) : IUseCase<ReleaseChatCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ReleaseChatCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationReleases);
        if (!who.IsSuccess) return Result<bool>.Failure(who.Error);
        var period = new ChatPeriod(command.From, command.To);
        if (period.ToRelease() is { } wrong) return Result<bool>.Failure(wrong);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var count = await archive.ReleaseAsync(command.CompanyId, period.Since(options.LocalOffset), period.Until(options.LocalOffset), cancellationToken);
        await audit.OperationAsync(command.CompanyId, "chat.preservation.released", "chat-messages", $"{period.From:yyyy-MM-dd} a {period.To:yyyy-MM-dd}: {count}",
            clock.GetUtcNow(), cancellationToken);
        await archive.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
