using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The case is over: what was preserved in the company goes back to the normal time and is then deleted.</summary>
public sealed class ReleaseChat(ChatOperation operation, IChatArchive archive, AuditedChange changes, AuditLines lines, ChatOptions options)
    : IUseCase<ReleaseChatCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ReleaseChatCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationReleases);
        if (!who.IsSuccess) return who.Error;
        var period = new ChatPeriod(command.From, command.To);
        if (period.ToRelease() is { } wrong) return wrong;
        var released = await changes.RunAsync(
            async token => Result<int>.Success(
                await archive.ReleaseAsync(command.CompanyId, period.Since(options.LocalOffset), period.Until(options.LocalOffset), token)),
            messages => lines.OnPeriod(ChatAuditActions.PreservationReleased, command.CompanyId, period, messages),
            cancellationToken);
        return released.AsDone();
    }
}
