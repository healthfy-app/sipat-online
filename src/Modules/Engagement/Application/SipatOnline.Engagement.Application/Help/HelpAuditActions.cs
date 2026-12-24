using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// What was done in the help, as the history keeps it. One already used does not change. What a person asks their
/// administration and what the administration asks the operation are told apart.
/// </summary>
public static class HelpAuditActions
{
    public const string RequestOpened = "help.request.opened";
    public const string RequestRead = "help.request.read";
    public const string RequestAnswered = "help.request.answered";
    public const string RequestClosed = "help.request.closed";

    public const string SupportOpened = "help.support.opened";
    public const string SupportRead = "help.support.read";
    public const string SupportAnswered = "help.support.answered";
    public const string SupportClosed = "help.support.closed";

    public const string FaqSaved = "help.faq.saved";
    public const string FaqRemoved = "help.faq.removed";
    public const string FaqOrdered = "help.faq.ordered";

    /// <summary>The people of the company ask their administration, or stopped being able to.</summary>
    public const string Enabled = "help.enabled";
    public const string Disabled = "help.disabled";

    public static string Opened(HelpRequest request) => request.ToOperation ? SupportOpened : RequestOpened;

    /// <summary>Read by someone who is not of the side that asked.</summary>
    public static string Read(HelpRequest request) => request.ToOperation ? SupportRead : RequestRead;

    public static string Answered(HelpRequest request) => request.ToOperation ? SupportAnswered : RequestAnswered;

    public static string Closed(HelpRequest request) => request.ToOperation ? SupportClosed : RequestClosed;
}
