using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// The requests someone reaches. Who reaches what is decided here, once; how it is read is the store's. For
/// <see cref="HelpScopeKind.ToAnswer"/> the administration reaches all of it, and a coordinator what the collaborators of
/// their units asked; what a coordinator (or an administrator) asks only the administration sees.
/// </summary>
public sealed record HelpScope(HelpScopeKind Kind, Guid Tenant, Guid User, CompanyReach Reach)
{
    public static HelpScope Mine(HelpViewer viewer) => new(HelpScopeKind.Mine, viewer.Tenant, viewer.User, viewer.Reach);

    public static HelpScope ToAnswer(HelpViewer viewer) => new(HelpScopeKind.ToAnswer, viewer.Tenant, viewer.User, viewer.Reach);

    public static HelpScope Support(HelpViewer viewer) => new(HelpScopeKind.Support, viewer.Tenant, viewer.User, viewer.Reach);

    public static HelpScope Everything { get; } = new(HelpScopeKind.Everything, Guid.Empty, Guid.Empty, CompanyReach.Operation);
}
