using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The chat of a company is on only when its plan has it.</summary>
public sealed class SwitchChat(ChatOperation operation, IChatSwitches switches, ChatAudit audit, TimeProvider clock) : IUseCase<SwitchChatCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SwitchChatCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        var company = await switches.CompanyAsync(command.CompanyId, cancellationToken);
        if (company is null) return ChatErrors.NoCompany;
        if (command.Enabled && !company.InPlan) return ChatErrors.PlanRequired(PlanFeatures.From(PlanFeature.Chat).ToString());
        if (company.ChatEnabled != command.Enabled)
        {
            await switches.SetChatAsync(command.CompanyId, command.Enabled, cancellationToken);
            await audit.OperationAsync(command.CompanyId, command.Enabled ? "chat.enabled" : "chat.disabled", "tenant", command.CompanyId.ToString("D"),
                clock.GetUtcNow(), cancellationToken);
            await switches.SaveAsync(cancellationToken);
        }

        return Done.Success;
    }
}
