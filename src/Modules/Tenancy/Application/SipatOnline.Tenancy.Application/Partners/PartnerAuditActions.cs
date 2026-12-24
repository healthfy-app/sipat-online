namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>How the history writes what was done to a partner, and to a company because of one.</summary>
public static class PartnerAuditActions
{
    /// <summary>What a line about a manager is about; the others are about a company or a partner, both a "tenant".</summary>
    public const string ManagerSubject = "user";

    /// <summary>The operation opened the partner with its first manager.</summary>
    public const string Created = "partner.created";

    public const string ManagerAdded = "partner.manager_added";

    /// <summary>Someone asked on the site to be a partner.</summary>
    public const string Applied = "partner.applied";

    public const string Approved = "partner.approved";
    public const string Refused = "partner.refused";

    /// <summary>The company is taken care of by the partner the line is about.</summary>
    public const string CompanyLinked = "tenant.partner_linked";

    public const string CompanyUnlinked = "tenant.partner_unlinked";

    /// <summary>A manager opened the demonstration of the partner the line is about.</summary>
    public const string DemoOpened = "tenant.demo.opened";
}
