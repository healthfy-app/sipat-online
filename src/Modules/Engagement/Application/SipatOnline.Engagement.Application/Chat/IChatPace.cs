namespace SipatOnline.Engagement.Application.Chat;

/// <summary>How fast a person writes, and the newest message of each group, as the chat keeps them in memory.</summary>
public interface IChatPace
{
    bool MayWrite(Guid user);

    void Wrote(Guid tenant, ChatPlace place, long id);

    /// <summary>The first time in a while the operation opens this group: then the visit is written down.</summary>
    bool FirstVisit(ChatViewer viewer, ChatPlace place);
}
