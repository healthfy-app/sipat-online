using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>What was exported of a company's chat: the period, who asked for it and why, and who took it out.</summary>
public sealed class ListChatExports(ChatOperation operation, IChatExportLog log) : IUseCase<ChatExportsQuery, IReadOnlyList<ChatExportLine>>
{
    public async Task<Result<IReadOnlyList<ChatExportLine>>> HandleAsync(ChatExportsQuery query, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSeesExports);
        return who.IsSuccess
            ? Result<IReadOnlyList<ChatExportLine>>.Success(await log.ListAsync(query.CompanyId, cancellationToken))
            : Result<IReadOnlyList<ChatExportLine>>.Failure(who.Error);
    }
}
