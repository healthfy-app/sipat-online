using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Application.Paces;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>
/// A comment as it will be kept, or why it cannot be: the same guard as the chat's. A text the guard refuses, or with a
/// blocked word, is written down as an attempt; what was typed is not.
/// </summary>
public sealed class CommentWriting(IWritingPace pace, IBlockedWords words, AuditedChange changes, AuditLines lines)
{
    public async Task<Result<string>> CheckAsync(CommentViewer viewer, string? text, CancellationToken cancellationToken)
    {
        if (!viewer.Enabled) return CommentErrors.Unavailable;
        var body = CommentWords.Of(text, CommentErrors.Empty);
        if (!body.IsSuccess) return body;
        if (viewer.Muted) return CommentErrors.Muted;
        if (!pace.MayWrite(viewer.User)) return CommentErrors.TooFast;
        if (CommentWords.Refusal(body.Value, CommentErrors.Unsafe) is { } refusal)
        {
            await changes.NoteAsync(lines.OnPerson(CommentAuditActions.Refused, viewer.User), cancellationToken);
            return refusal;
        }

        if (await words.FindAsync(body.Value, cancellationToken) is null) return body;
        await changes.NoteAsync(lines.OnPerson(CommentAuditActions.Blocked, viewer.User), cancellationToken);
        return CommentErrors.BlockedWord;
    }
}
