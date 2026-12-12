using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>
/// The operation exports the chat of a company, at its request, to a spreadsheet: who asked and why are written in it,
/// its code is kept, and the messages may be kept past their normal time until the case is over.
/// </summary>
public sealed class ExportChat(ChatOperation operation, IChatArchive archive, ChatExportFiling filing, ChatOptions options, TimeProvider clock)
    : IUseCase<ExportChatCommand, ChatExportFile>
{
    public async Task<Result<ChatExportFile>> HandleAsync(ExportChatCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationExports);
        if (!who.IsSuccess) return Result<ChatExportFile>.Failure(who.Error);
        var request = command.Request;
        var order = ChatExportOrder.Of(request.RequestedBy, request.Reason);
        if (!order.IsSuccess) return Result<ChatExportFile>.Failure(order.Error);
        var period = new ChatPeriod(request.From, request.To);
        if (period.ToExport() is { } wrong) return Result<ChatExportFile>.Failure(wrong);
        var company = await archive.CompanyAsync(command.CompanyId, cancellationToken);
        if (company is null) return Result<ChatExportFile>.Failure(ChatErrors.NoCompany);

        var all = string.IsNullOrEmpty(request.Group) || request.Group == ChatGroups.All;
        Guid? unit = null;
        if (!all && request.Group != ChatGroups.General)
        {
            if (!Guid.TryParse(request.Group, out var id) || !company.Units.ContainsKey(id)) return Result<ChatExportFile>.Failure(ChatErrors.NoGroup);
            unit = id;
        }

        var scope = new ChatArchiveScope(command.CompanyId, period.Since(options.LocalOffset), period.Until(options.LocalOffset), all, unit);
        var count = await archive.CountAsync(scope, cancellationToken);
        if (count == 0) return Result<ChatExportFile>.Failure(ChatErrors.NothingToExport);
        if (count > ChatLimits.MaximumExport) return Result<ChatExportFile>.Failure(ChatErrors.TooMuchToExport(count));
        return Result<ChatExportFile>.Success(await filing.WriteAsync(new ChatExportJob(company, scope, period, order.Value, request.Preserve, who.Value), clock.GetUtcNow(),
            cancellationToken));
    }
}
