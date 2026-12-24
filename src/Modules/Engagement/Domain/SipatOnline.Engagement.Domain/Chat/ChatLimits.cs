namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>The sizes the chat keeps to.</summary>
public static class ChatLimits
{
    /// <summary>The notice a person confirms before using the chat; raise it when its text changes.</summary>
    public const int NoticeVersion = 3;

    /// <summary>
    /// How many days what is said in the chat, and under the videos, is kept. The notice a person confirms says it, so it
    /// is not a setting: it changes with the texts.
    /// </summary>
    public const int KeptDays = 180;

    public const int MaximumLength = 2000;
    public const int PageSize = 50;

    /// <summary>The unread messages of a group are counted up to here: from there on, the screens say "99+".</summary>
    public const int UnreadCounted = 100;

    public const int RemovalReasonLength = 200;
    public const int MuteReasonLength = 200;
    public const int ReportsShown = 200;
    public const int AuditShown = 300;
    public const int MaximumWords = 2000;
    public const int WordLength = 60;
    public const int WordKeyLength = 2;
    public const int MaximumExport = 50_000;
    public const int ExportsShown = 100;
    public const int ExportDays = 366;
    public const int RequesterMinimum = 3;
    public const int RequesterMaximum = 150;
    public const int ExportReasonMinimum = 5;
    public const int ExportReasonMaximum = 300;
    public const int PreservedReasonLength = 200;
}
