using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// The pace of the chat also holds the changes of picture and character: one budget for what someone puts before the
/// others. Calls the chat until it moves to its module (phase 3c).
/// </summary>
public sealed class ChatPulseChangePace(ChatPulse pulse) : IChangePace
{
    public bool MayChange(Guid userId) => pulse.MayWrite(userId);
}
