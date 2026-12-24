using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A page of the moderation's desk as the database keeps it: its comments, and the ones they are read with.</summary>
/// <param name="More">There are older ones after it.</param>
/// <param name="IsConversation">Each comment is read with its answers. A report or a removal is about one comment, and shows what it answered.</param>
/// <param name="Parents">What the answers of the page were given to.</param>
public sealed record CommentDeskPage(IReadOnlyList<VideoCommentEntity> Comments, bool More, bool IsConversation,
    IReadOnlyList<VideoCommentEntity> Replies, IReadOnlyList<VideoCommentEntity> Parents);
