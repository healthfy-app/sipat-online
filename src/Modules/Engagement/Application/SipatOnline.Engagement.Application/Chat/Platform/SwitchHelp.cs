using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>What the administration asks the operation is always on: this is what the people ask their administration.</summary>
public sealed class SwitchHelp(ChatOperation operation, IChatSwitches switches, ChatAudit audit, TimeProvider clock) : IUseCase<SwitchHelpCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SwitchHelpCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return Result<bool>.Failure(who.Error);
        var company = await switches.CompanyAsync(command.CompanyId, cancellationToken);
        if (company is null) return Result<bool>.Failure(ChatErrors.NoCompany);
        if (company.HelpDisabled == command.Enabled)
        {
            await switches.SetHelpAsync(command.CompanyId, command.Enabled, cancellationToken);
            await audit.OperationAsync(command.CompanyId, command.Enabled ? "help.enabled" : "help.disabled", "tenant", command.CompanyId.ToString("D"),
                clock.GetUtcNow(), cancellationToken);
            await switches.SaveAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
