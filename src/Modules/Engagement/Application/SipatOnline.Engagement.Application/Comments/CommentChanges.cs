using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>
/// How a comment that is there changes: held from before it is looked at, so two people deciding about it go one after the
/// other, and kept together with its line in the history. The number of comments of its video is counted again.
/// </summary>
public sealed class CommentChanges(ICommentStore comments, ICommentTotals totals, AuditedChange changes, AuditLines lines)
{
    /// <summary>Runs <paramref name="change"/>, which looks for the comment and decides, with the comment held.</summary>
    public Task<Result<Done>> HoldingAsync(long commentId, Func<CancellationToken, Task<Result<ChangeTrace>>> change, CancellationToken cancellationToken) =>
        changes.KeepAsync(async token =>
        {
            await comments.HoldAsync(commentId, token);
            return await change(token);
        }, cancellationToken);

    /// <summary>Keeps what changed in the comment, and gives the line it leaves.</summary>
    public async Task<Result<ChangeTrace>> KeepAsync(CommentEntry comment, string action, CancellationToken cancellationToken)
    {
        await comments.UpdateAsync(comment, cancellationToken);
        totals.Forget(comment);
        return ChangeTrace.Of(lines.Here(action, "video-comment", comment.Id.ToString(CultureInfo.InvariantCulture)));
    }
}
