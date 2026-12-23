namespace SipatOnline.BuildingBlocks.Application;

/// <summary>Who a line of the history says made the change, when it was not a person signed in.</summary>
public static class AuditActors
{
    /// <summary>The platform itself: a job in the background, or a change nobody signed in for.</summary>
    public const string System = "system";

    /// <summary>The site: a purchase or a payment, before its company has anyone.</summary>
    public const string Site = "site";
}
