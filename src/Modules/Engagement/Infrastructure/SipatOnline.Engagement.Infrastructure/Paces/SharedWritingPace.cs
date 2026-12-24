using SipatOnline.Engagement.Application.Paces;
using SipatOnline.Infrastructure.Paces;

namespace SipatOnline.Engagement.Infrastructure.Paces;

/// <summary>The chat, the comments and the help count together: one person, one limit.</summary>
public sealed class SharedWritingPace(WritingPace pace) : IWritingPace
{
    public bool MayWrite(Guid user) => pace.MayWrite(user);
}
