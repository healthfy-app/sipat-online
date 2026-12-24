using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>What the administration asks the operation is always on: this is what the people ask their administration.</summary>
public sealed class SwitchHelp(ChatOperation operation, IChatSwitches switches, AuditedChange changes, AuditLines lines) : IUseCase<SwitchHelpCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SwitchHelpCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        if (await switches.CompanyAsync(command.CompanyId, cancellationToken) is null) return ChatErrors.NoCompany;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await switches.SetHelpAsync(command.CompanyId, command.Enabled, token),
                lines.OnCompany(command.Enabled ? HelpAuditActions.Enabled : HelpAuditActions.Disabled, command.CompanyId)),
            cancellationToken);
    }
}
