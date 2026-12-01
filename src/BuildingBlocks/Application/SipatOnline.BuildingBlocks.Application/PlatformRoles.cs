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
}
