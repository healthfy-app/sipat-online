using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>The operation from outside the companies: the only one who switches the chat, blocks words and exports.</summary>
public sealed class ChatOperation(ITenantContext tenantContext, ICurrentActor actor)
{
    /// <summary>The operator, or the refusal given.</summary>
    public Result<Guid> Who(DomainError refusal) =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null && Guid.TryParse(actor.UserId, out var id)
            ? Result<Guid>.Success(id) : Result<Guid>.Failure(refusal);
}
