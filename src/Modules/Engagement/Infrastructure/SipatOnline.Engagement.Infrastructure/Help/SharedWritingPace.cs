using SipatOnline.Engagement.Application.Help;
using SipatOnline.Infrastructure.Paces;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The pace of the chat counts the help and the comments too: one person, one limit.</summary>
public sealed class SharedWritingPace(WritingPace pace) : IWritingPace
{
    public bool MayWrite(Guid user) => pace.MayWrite(user);
}
