using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>How many comments a video has, kept for a moment; forgotten whenever what is in sight under it changes.</summary>
public interface ICommentTotals
{
    void Forget(CommentEntry entry);
}
