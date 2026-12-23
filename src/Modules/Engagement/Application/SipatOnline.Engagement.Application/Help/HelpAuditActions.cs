namespace SipatOnline.Engagement.Application.Help;

/// <summary>What was done in the help, as the history keeps it. One already used does not change.</summary>
public static class HelpAuditActions
{
    /// <summary>The people of the company ask their administration, or stopped being able to.</summary>
    public const string Enabled = "help.enabled";
    public const string Disabled = "help.disabled";
}
