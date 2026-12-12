namespace SipatOnline.Infrastructure.Chat;

/// <summary>How long what is written in the chat, the comments and the help is kept: the database's rule, read by the retention.</summary>
public static class ChatStorage
{
    public static readonly TimeSpan Kept = TimeSpan.FromDays(180);
}
