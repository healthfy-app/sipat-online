using SipatOnline.Engagement.Application.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>What the desk shows beside the comments of a page: whose they are, what was reported or done about them, and whom the reader may silence.</summary>
/// <param name="Muteable">The authors whoever reads moderates.</param>
/// <param name="Units">The names of the units of the authors.</param>
/// <param name="Reports">What the open reports of each comment are about.</param>
/// <param name="Removers">Who removed the ones removed.</param>
public sealed record CommentDeskFacts(IReadOnlyDictionary<Guid, CommentAuthor> Authors, IReadOnlySet<Guid> Muteable, IReadOnlySet<Guid> Muted,
    IReadOnlyDictionary<Guid, string> Units, ILookup<long, string> Reports, IReadOnlyDictionary<Guid, string> Removers);
