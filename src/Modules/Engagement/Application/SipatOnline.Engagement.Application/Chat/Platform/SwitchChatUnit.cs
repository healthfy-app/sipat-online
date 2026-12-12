using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed class SwitchChatUnit(ChatOperation operation, IChatSwitches switches, ChatAudit audit, TimeProvider clock) : IUseCase<SwitchChatUnitCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SwitchChatUnitCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return Result<bool>.Failure(who.Error);
        var enabled = await switches.UnitAsync(command.CompanyId, command.UnitId, cancellationToken);
        if (enabled is null) return Result<bool>.Failure(ChatErrors.NoUnit);
        if (enabled != command.Enabled)
        {
            await switches.SetUnitAsync(command.CompanyId, command.UnitId, command.Enabled, cancellationToken);
            await audit.OperationAsync(command.CompanyId, command.Enabled ? "chat.unit.enabled" : "chat.unit.disabled", "chat-group",
                command.UnitId.ToString("D"), clock.GetUtcNow(), cancellationToken);
            await switches.SaveAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
