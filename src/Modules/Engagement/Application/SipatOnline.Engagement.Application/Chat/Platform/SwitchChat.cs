using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The chat of a company is on only when its plan has it.</summary>
public sealed class SwitchChat(ChatOperation operation, IChatSwitches switches, AuditedChange changes, AuditLines lines) : IUseCase<SwitchChatCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SwitchChatCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        var company = await switches.CompanyAsync(command.CompanyId, cancellationToken);
        if (company is null) return ChatErrors.NoCompany;
        if (command.Enabled && !company.InPlan) return ChatErrors.PlanRequired(PlanFeatures.From(PlanFeature.Chat).ToString());
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await switches.SetChatAsync(command.CompanyId, command.Enabled, token),
                lines.OnCompany(command.Enabled ? ChatAuditActions.Enabled : ChatAuditActions.Disabled, command.CompanyId)),
            cancellationToken);
    }
}
