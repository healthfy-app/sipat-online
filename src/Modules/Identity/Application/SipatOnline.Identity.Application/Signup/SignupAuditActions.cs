namespace SipatOnline.Identity.Application.Signup;

/// <summary>What the history records of a signup.</summary>
public static class SignupAuditActions
{
    /// <summary>A request waits for someone of the company.</summary>
    public const string Received = "signup.request.received";

    /// <summary>Someone was let in at once by a direct link or door.</summary>
    public const string EnteredByLink = "signup.request.entered_by_link";

    /// <summary>Someone was let in at once by the HR list.</summary>
    public const string EnteredByList = "signup.request.entered_by_list";
}
