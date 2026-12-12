using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>
/// A comment as it will be kept, or why it cannot be: the same guard as the chat's. A text the guard refuses, or with a
/// blocked word, is written down as an attempt; what was typed is not.
/// </summary>
public sealed class CommentWriting(IWritingPace pace, IBlockedWords words, CommentAudit audit, ICommentStore comments)
{
    public async Task<Result<string>> CheckAsync(CommentViewer viewer, string? text, CancellationToken cancellationToken)
    {
        if (!viewer.Enabled) return Result<string>.Failure(CommentErrors.Unavailable);
        var body = CommentWords.Of(text, CommentErrors.Empty);
        if (!body.IsSuccess) return body;
        if (viewer.Muted) return Result<string>.Failure(CommentErrors.Muted);
        if (!pace.MayWrite(viewer.User)) return Result<string>.Failure(CommentErrors.TooFast);
        if (CommentWords.Refusal(body.Value, "os comentários não aceitam") is { } refusal)
        {
            await RefusedAsync(viewer, "comment.refused", cancellationToken);
            return Result<string>.Failure(refusal);
        }

        if (await words.FindAsync(body.Value, cancellationToken) is null) return body;
        await RefusedAsync(viewer, "comment.blocked", cancellationToken);
        return Result<string>.Failure(CommentErrors.BlockedWord);
    }

    private async Task RefusedAsync(CommentViewer viewer, string action, CancellationToken cancellationToken)
    {
        await audit.WriteAsync(viewer, action, "user", viewer.User.ToString("D"), cancellationToken);
        await comments.SaveAsync(cancellationToken);
    }
}
