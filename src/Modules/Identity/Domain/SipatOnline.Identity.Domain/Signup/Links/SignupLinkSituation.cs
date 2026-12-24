namespace SipatOnline.Identity.Domain.Signup.Links;

/// <summary>Whether a link takes people now, and what stops it when it does not.</summary>
public enum SignupLinkSituation
{
    Open,

    /// <summary>The company closed it.</summary>
    Closed,

    /// <summary>Its date passed.</summary>
    Expired,

    /// <summary>All its places were taken.</summary>
    Full
}
