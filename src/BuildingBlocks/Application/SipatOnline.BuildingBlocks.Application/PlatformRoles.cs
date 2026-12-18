namespace SipatOnline.BuildingBlocks.Application;

public static class PlatformRoles
{
    public const string PlatformOperator = "PlatformOperator";
    public const string ClientAdmin = "ClientAdmin";
    public const string Participant = "Participant";

    /// <summary>
    /// Given by the session to who coordinates at least one unit; no account keeps it. It opens the doors of the units'
    /// administration, and what is behind each one asks <see cref="ICompanyReach"/> which units they are.
    /// </summary>
    public const string Coordinator = "Coordinator";

    /// <summary>A manager of a partner (a reseller): signs in at the partner's address and takes care of its companies.</summary>
    public const string PartnerManager = "PartnerManager";

    /// <summary>
    /// Asked of ICurrentActor, never kept in an account or a sign-in: the manager of a partner working inside one of its companies. Only the doors
    /// that say they let a partner in (PartnerAccess) open for it.
    /// </summary>
    public const string ActingPartner = "ActingPartner";
}
