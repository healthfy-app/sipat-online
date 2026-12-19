using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Who is in the chat, where, and what they may do there.</summary>
public sealed class ChatAccess(ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IChatDirectory directory)
{
    public async Task<Result<ChatViewer>> ViewerAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var user))
            return Result<ChatViewer>.Failure(ChatErrors.Unavailable);
        // the partner's manager reads the company's groups as the operation does (writing is closed to them), without its help
        var partner = actor.IsInRole(PlatformRoles.ActingPartner);
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator) || partner;
        var member = await directory.MemberAsync(user, cancellationToken);
        if (member is null || !member.IsActive || (!operation && member.TenantId != tenant.Value)) return Result<ChatViewer>.Failure(ChatErrors.NotMember);
        var company = await directory.CompanyAsync(tenant.Value, cancellationToken);
        return Result<ChatViewer>.Success(new ChatViewer(tenant.Value, user, member.Name, operation ? null : member.UnitId, operation,
            await companyReach.CurrentAsync(cancellationToken), company is { HasChat: true }, company is { HasHelp: true } && !partner));
    }

    /// <summary>Someone in a company whose chat is on.</summary>
    public async Task<Result<ChatViewer>> OpenViewerAsync(CancellationToken cancellationToken)
    {
        var found = await ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Available ? found : Result<ChatViewer>.Failure(ChatErrors.CompanyOff);
    }

    /// <summary>Someone who moderates: the administration, the operation, or a coordinator in their units.</summary>
    public async Task<Result<ChatViewer>> ModeratorAsync(CancellationToken cancellationToken, bool needsOpen = true)
    {
        var found = needsOpen ? await OpenViewerAsync(cancellationToken) : await ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Moderates ? found : Result<ChatViewer>.Failure(ChatErrors.ModeratorsOnly);
    }

    /// <summary>The group asked for, when the viewer is in it.</summary>
    public async Task<Result<ChatPlace>> PlaceAsync(ChatViewer viewer, string? group, CancellationToken cancellationToken)
    {
        if (!ChatGroups.TryRead(group, out var unit)) return Result<ChatPlace>.Failure(ChatErrors.NoGroup);
        return await SeesAsync(viewer, unit, cancellationToken) ? Result<ChatPlace>.Success(new ChatPlace(unit)) : Result<ChatPlace>.Failure(ChatErrors.NoGroup);
    }

    /// <summary>The viewer is in this group: everyone is in the general one; a unit's is open and theirs.</summary>
    public async Task<bool> SeesAsync(ChatViewer viewer, Guid? unit, CancellationToken cancellationToken) =>
        unit is not { } id || (viewer.IsIn(id) && await directory.OpenUnitAsync(id, cancellationToken));
}
