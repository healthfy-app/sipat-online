using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Turns the chat of one unit of a company on or off.</summary>
public sealed class SwitchChatUnit(ChatOperation operation, IChatSwitches switches, AuditedChange changes, AuditLines lines)
    : IUseCase<SwitchChatUnitCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SwitchChatUnitCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        if (!await switches.HasUnitAsync(command.CompanyId, command.UnitId, cancellationToken)) return ChatErrors.NoUnit;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await switches.SetUnitAsync(command.CompanyId, command.UnitId, command.Enabled, token),
                lines.OnUnit(command.Enabled ? ChatAuditActions.UnitEnabled : ChatAuditActions.UnitDisabled, command.CompanyId, command.UnitId)),
            cancellationToken);
    }
}
