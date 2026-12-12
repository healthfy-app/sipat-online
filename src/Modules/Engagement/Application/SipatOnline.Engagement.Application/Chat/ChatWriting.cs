using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Application.Comments;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Whether this person may write this text now. The attempts refused for what they carry are written down; what was typed is not.</summary>
public sealed class ChatWriting(IChatPresence presence, IChatPace pace, IBlockedWords words, IChatPosts posts, ChatAudit audit)
{
    /// <summary>The text cleaned, when it may be written.</summary>
    public async Task<Result<string>> CheckAsync(ChatViewer viewer, string? text, CancellationToken cancellationToken)
    {
        var body = ChatWords.Of(text);
        if (!body.IsSuccess) return body;
        if (!viewer.Operation)
        {
            if (!await presence.AcceptedAsync(viewer.User, cancellationToken)) return Result<string>.Failure(ChatErrors.NoticeRequired);
            if (await presence.MutedAsync(viewer.User, cancellationToken)) return Result<string>.Failure(ChatErrors.Muted);
        }

        if (!pace.MayWrite(viewer.User)) return Result<string>.Failure(ChatErrors.TooFast);
        if (ChatWords.Refusal(body.Value) is { } refusal) return await RefusedAsync(viewer, "chat.message.refused", refusal, cancellationToken);
        if (await words.FindAsync(body.Value, cancellationToken) is not null) return await RefusedAsync(viewer, "chat.message.blocked", ChatErrors.WordBlocked, cancellationToken);
        return body;
    }

    private async Task<Result<string>> RefusedAsync(ChatViewer viewer, string action, DomainError error, CancellationToken cancellationToken)
    {
        await audit.PersonAsync(viewer, action, viewer.User, cancellationToken);
        await posts.SaveAsync(cancellationToken);
        return Result<string>.Failure(error);
    }
}
