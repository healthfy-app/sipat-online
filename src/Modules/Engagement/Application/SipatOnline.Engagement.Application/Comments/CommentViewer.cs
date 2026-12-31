using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Who is at the comments: in which company, and what they are there.</summary>
/// <param name="Moderates">Moderates under every video: the administration and the operation. A coordinator moderates in their own place, what is of their units' people.</param>
/// <param name="Reach">How far they reach in the moderation.</param>
public sealed record CommentViewer(Guid Tenant, Guid User, string Name, string? Picture, bool Operation, bool Moderates, bool Muted, bool Enabled, CompanyReach Reach)
{
    /// <summary>
    /// The manager of the company's partner: they read the comments the participants read. They neither answer nor moderate,
    /// and what was taken down is not theirs to read.
    /// </summary>
    public bool Partner => Reach.ForPartner;

    /// <summary>The same, looking at the conversation as nobody of it: nothing there is theirs, and they do not moderate it.</summary>
    public CommentViewer Observing() => this with { User = Guid.Empty, Picture = null, Moderates = false };
}
