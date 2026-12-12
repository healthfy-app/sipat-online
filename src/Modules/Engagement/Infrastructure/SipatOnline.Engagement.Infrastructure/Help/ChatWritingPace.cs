using SipatOnline.Engagement.Application.Help;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The pace of the chat counts the help too: one person, one limit.</summary>
public sealed class ChatWritingPace(ChatPulse pulse) : IWritingPace
{
    public bool MayWrite(Guid user) => pulse.MayWrite(user);
}
