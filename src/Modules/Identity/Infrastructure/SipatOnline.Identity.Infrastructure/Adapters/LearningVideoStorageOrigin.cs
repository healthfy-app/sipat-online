using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The session answers with the address of the video storage, which Learning tells.</summary>
public sealed class LearningVideoStorageOrigin(IVideoFileHost files) : IVideoStorageOrigin
{
    public string? Origin => files.Origin;
}
