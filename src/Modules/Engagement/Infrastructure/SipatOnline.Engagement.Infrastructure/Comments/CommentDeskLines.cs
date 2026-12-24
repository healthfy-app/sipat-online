using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments of a page of the desk as whoever moderates reads them.</summary>
/// <param name="titles">The names of the trainings they reach.</param>
public sealed class CommentDeskLines(CommentViewer viewer, CommentDeskPage page, CommentDeskFacts facts, IReadOnlyDictionary<Guid, string> titles)
{
    public IReadOnlyList<ModeratedComment> All() => page.Comments.Select(Line).ToArray();

    private ModeratedComment Line(VideoCommentEntity item)
    {
        var author = AuthorOf(item);
        var parent = page.IsConversation ? null : page.Parents.FirstOrDefault(other => other.Id == item.ParentId);
        return new ModeratedComment(item.Id, Veiled(item) ? Guid.Empty : item.AuthorId, author.Name, author.Picture,
            author.UnitId is { } unit ? facts.Units.GetValueOrDefault(unit) : null, item.AuthorId == viewer.User, item.FromOperation, item.FromCompany,
            facts.Muted.Contains(item.AuthorId), item.Body, item.SentAt, item.VideoTitle, CommentDeskView.Training(viewer, titles, item.SipatEventId),
            item.RemovedAt is not null, CommentDeskView.RemovedBy(viewer, item.AuthorId, item.RemovedBy, facts.Removers),
            item.HiddenAt is not null, item.PreservedAt is not null, facts.Reports[item.Id].ToArray(),
            parent is null ? null : new CommentContext(AuthorOf(parent).Name, parent.Body), Replies(item),
            CommentDeskView.MayMute(viewer, item.AuthorId, item.FromOperation, facts.Muteable.Contains(item.AuthorId)),
            CommentDeskView.MayModerate(viewer, item.AuthorId, item.FromOperation, author.UnitId));
    }

    private IReadOnlyList<ModeratedComment> Replies(VideoCommentEntity item) =>
        page.IsConversation && item.ParentId is null ? page.Replies.Where(reply => reply.ParentId == item.Id).Select(Line).ToArray() : [];

    private CommentAuthor AuthorOf(VideoCommentEntity item) => Veiled(item) ? CommentAuthor.Company : Known(item);

    private bool Veiled(VideoCommentEntity item) => CommentDeskView.Veiled(viewer, item.FromCompany, item.AuthorId, Known(item).UnitId);

    private CommentAuthor Known(VideoCommentEntity item) => CommentAuthor.Of(facts.Authors.GetValueOrDefault(item.AuthorId), item.FromOperation);
}
