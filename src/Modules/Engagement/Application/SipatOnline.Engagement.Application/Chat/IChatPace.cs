namespace SipatOnline.Engagement.Application.Chat;

/// <summary>How fast a person writes, as the chat keeps it in memory.</summary>
public interface IChatPace
{
    bool MayWrite(Guid user);

    /// <summary>The first time in a while the operation opens this group: then the visit is written down.</summary>
    bool FirstVisit(ChatViewer viewer, ChatPlace place);
}
