using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure.Paces;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The pace of the chat also holds the changes of picture and character: one budget for what someone puts before the others.</summary>
public sealed class SharedChangePace(WritingPace pace) : IChangePace
{
    public bool MayChange(Guid userId) => pace.MayWrite(userId);
}
