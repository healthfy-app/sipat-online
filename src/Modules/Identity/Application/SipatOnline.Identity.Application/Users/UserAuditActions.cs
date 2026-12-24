namespace SipatOnline.Identity.Application.Users;

/// <summary>How the history of a company writes what was done to an account.</summary>
public static class UserAuditActions
{
    public const string Provisioned = "identity.user.provisioned";

    /// <summary>The account was made by the operation, from its own address.</summary>
    public const string ProvisionedByOperation = "identity.platform_user.provisioned";

    /// <summary>Someone was given the whole platform, as an operator. It is of no company.</summary>
    public const string OperatorCreated = "identity.platform_operator.created";

    /// <summary>Someone started administrating the company.</summary>
    public const string LevelGiven = "identity.user.promoted_to_admin";

    public const string AdministratorRemoved = "identity.user.admin_removed";

    /// <summary>Someone started managing a partner: they take care of its companies, and administrate none of them.</summary>
    public const string PartnerManagementGiven = "identity.user.promoted_to_partner_manager";

    public const string Renamed = "identity.user.renamed";
    public const string Activated = "identity.user.activated";
    public const string Deactivated = "identity.user.deactivated";
    public const string LoginChanged = "identity.user.login_changed";
    public const string PasswordReset = "identity.user.password_reset";

    /// <summary>The person chose a new password by the link sent to their e-mail.</summary>
    public const string PasswordRecovered = "identity.user.password_recovered";

    /// <summary>A unit given to someone to coordinate, or taken from them. The subject is "person:unit".</summary>
    public const string CoordinationGiven = "identity.coordination.given";

    public const string CoordinationRemoved = "identity.coordination.removed";

    /// <summary>Taken out of the company, erasing nothing.</summary>
    public const string Deleted = "identity.user.deleted";

    /// <summary>The registration, contact, unit or sector of someone, changed in their form.</summary>
    public const string ProfileChanged = "identity.user.profile_changed";

    /// <summary>Many people put in a unit or a sector at once. The subject is "unit:count" or "sector:count".</summary>
    public const string PlacementChanged = "identity.users.placement_changed";

    /// <summary>The HR sheet saved. The subject is "created=X;updated=Y", with ";passwords=Z" when it changed passwords.</summary>
    public const string Imported = "identity.users.imported";
}
