namespace SipatOnline.Engagement.Application.Chat;

/// <summary>
/// What was done in the chat, as the history keeps it: every act of moderation, and every attempt refused. The page of the
/// moderation reads these words back, so one already used does not change.
/// </summary>
public static class ChatAuditActions
{
    /// <summary>How every one of them begins.</summary>
    public const string Prefix = "chat.";

    public const string NoticeAccepted = "chat.notice.accepted";
    public const string GroupOpenedByOperation = "chat.group.opened_by_operation";

    public const string MessageRefused = "chat.message.refused";
    public const string MessageBlocked = "chat.message.blocked";
    public const string MessageRemoved = "chat.message.removed";
    public const string MessageRemovedByAuthor = "chat.message.removed_by_author";
    public const string MessageReported = "chat.message.reported";
    public const string ReportDismissed = "chat.report.dismissed";

    /// <summary>One list of silenced people serves the chat and the comments, and so does its line.</summary>
    public const string PersonMuted = "chat.person.muted";
    public const string PersonUnmuted = "chat.person.unmuted";

    public const string WordsAdded = "chat.words.added";
    public const string WordsRemoved = "chat.words.removed";

    public const string Enabled = "chat.enabled";
    public const string Disabled = "chat.disabled";
    public const string UnitEnabled = "chat.unit.enabled";
    public const string UnitDisabled = "chat.unit.disabled";

    public const string Exported = "chat.exported";
    public const string ExportedAndPreserved = "chat.exported_and_preserved";
    public const string PreservationReleased = "chat.preservation.released";
}
