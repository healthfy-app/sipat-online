using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfCommentQueries(CommentPageReading page, CommentDeskReading desk) : ICommentQueries
{
    public Task<VideoCommentPage> PageAsync(CommentViewer viewer, CommentPlace place, long? before, CancellationToken cancellationToken) =>
        page.PageAsync(viewer, place, before, cancellationToken);

    public Task<IReadOnlyList<VideoComment>> RepliesAsync(CommentViewer viewer, long commentId, long? after, CancellationToken cancellationToken) =>
        page.RepliesAsync(viewer, commentId, after, cancellationToken);

    public Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken) =>
        desk.DeskAsync(viewer, filter, cancellationToken);

    public Task<CommentAttention> AttentionAsync(CommentViewer viewer, CancellationToken cancellationToken) => desk.AttentionAsync(viewer, cancellationToken);

    public Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken) => desk.MutedAsync(viewer, cancellationToken);
}
