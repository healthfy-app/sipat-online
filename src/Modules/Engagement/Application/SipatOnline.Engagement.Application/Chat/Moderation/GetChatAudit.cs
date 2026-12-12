using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>What was done in the company's chat: who, what and when. The administrator of the whole company reads it.</summary>
public sealed class GetChatAudit(ChatAccess access, IChatQueries queries) : IUseCase<ChatAuditQuery, IReadOnlyList<ChatAuditLine>>
{
    public async Task<Result<IReadOnlyList<ChatAuditLine>>> HandleAsync(ChatAuditQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken, needsOpen: false);
        if (!found.IsSuccess) return Result<IReadOnlyList<ChatAuditLine>>.Failure(found.Error);
        if (!found.Value.Reach.WholeCompany) return Result<IReadOnlyList<ChatAuditLine>>.Failure(ChatErrors.AuditOfAdministrator);
        return Result<IReadOnlyList<ChatAuditLine>>.Success(await queries.AuditAsync(found.Value.Tenant, cancellationToken));
    }
}
