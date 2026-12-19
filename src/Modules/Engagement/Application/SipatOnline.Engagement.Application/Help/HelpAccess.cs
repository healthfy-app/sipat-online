using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>Who is at the help: one of the people of a company (or the operation inside it), or the operation at its own address.</summary>
public sealed class HelpAccess(ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IHelpDirectory directory)
{
    /// <summary>Someone inside the company of the request: of it, or the operation.</summary>
    public async Task<Result<HelpViewer>> ViewerAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var user))
            return Result<HelpViewer>.Failure(HelpErrors.CompanyRequired);
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        // the manager of the company's partner is not one of its people either: which doors open for them is PartnerAllowList's
        var partner = actor.IsInRole(PlatformRoles.ActingPartner);
        var member = await directory.MemberAsync(user, cancellationToken);
        if (member is null || !member.IsActive || (!operation && !partner && member.TenantId != tenant.Value)) return Result<HelpViewer>.Failure(HelpErrors.NotMember);
        var enabled = await directory.EnabledAsync(tenant.Value, cancellationToken);
        return Result<HelpViewer>.Success(new HelpViewer(tenant.Value, user, operation, await companyReach.CurrentAsync(cancellationToken), enabled, partner));
    }

    /// <summary>The operation at its own address, looking at every company.</summary>
    public Result<HelpViewer> Operation() =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null && Guid.TryParse(actor.UserId, out var user)
            ? Result<HelpViewer>.Success(new HelpViewer(Guid.Empty, user, true, CompanyReach.Operation, true))
            : Result<HelpViewer>.Failure(HelpErrors.OperationOnly);
}
