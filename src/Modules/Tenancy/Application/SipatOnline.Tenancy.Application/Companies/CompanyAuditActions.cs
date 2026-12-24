namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// How the history writes what was done to a company. The screens and the queries read these words, so none of them changes.
/// The last open day has its own, <see cref="BuildingBlocks.Domain.CompanyAccess.ChangedAction"/>.
/// </summary>
public static class CompanyAuditActions
{
    /// <summary>What the line is about: the company, by its id.</summary>
    public const string Subject = "tenant";

    /// <summary>The operation created the company with its administrator.</summary>
    public const string Provisioned = "tenant.provisioned";

    /// <summary>The company was opened by a purchase on the site.</summary>
    public const string Bought = "tenant.bought";

    public const string PlanChanged = "tenant.plan.changed";
    public const string PeopleLimitChanged = "tenant.people_limit.changed";
    public const string Avatar3dEnabled = "tenant.avatar_3d.enabled";
    public const string Avatar3dDisabled = "tenant.avatar_3d.disabled";
    public const string DrawEnabled = "tenant.draw.enabled";
    public const string DrawDisabled = "tenant.draw.disabled";
    public const string DemoMarked = "tenant.demo.marked";
    public const string DemoUnmarked = "tenant.demo.unmarked";
    public const string CityChanged = "tenant.city.changed";
    public const string CityCleared = "tenant.city.cleared";
    public const string Reactivated = "tenant.reactivated";
    public const string Deactivated = "tenant.deactivated";
    public const string AppearanceUpdated = "tenant.appearance.updated";

    /// <summary>The company an order had opened by mistake gave its place to the one the customer has. The line is of the first, about the second.</summary>
    public const string Joined = "tenant.joined";

    /// <summary>Someone who is not of the company went in.</summary>
    public const string Entered = "tenant.entered";
}
