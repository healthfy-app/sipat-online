using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Application.Paces;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Whether this person may write this text now. The attempts refused for what they carry are written down; what was typed is not.</summary>
public sealed class ChatWriting(IChatPresence presence, IWritingPace pace, IBlockedWords words, AuditedChange changes, AuditLines lines)
{
    /// <summary>The text cleaned, when it may be written.</summary>
    public async Task<Result<string>> CheckAsync(ChatViewer viewer, string? text, CancellationToken cancellationToken)
    {
        // the partner's manager only reads: the company speaks for itself
        if (viewer.Partner) return ChatErrors.NotMember;
        var body = ChatWords.Of(text);
        if (!body.IsSuccess) return body;
        if (!viewer.Operation)
        {
            if (!await presence.AcceptedAsync(viewer.User, cancellationToken)) return ChatErrors.NoticeRequired;
            if (await presence.MutedAsync(viewer.User, cancellationToken)) return ChatErrors.Muted;
        }

        if (!pace.MayWrite(viewer.User)) return ChatErrors.TooFast;
        if (ChatWords.Refusal(body.Value) is { } refusal) return await RefusedAsync(viewer, ChatAuditActions.MessageRefused, refusal, cancellationToken);
        if (await words.FindAsync(body.Value, cancellationToken) is not null)
            return await RefusedAsync(viewer, ChatAuditActions.MessageBlocked, ChatErrors.WordBlocked, cancellationToken);
        return body;
    }

    private async Task<Result<string>> RefusedAsync(ChatViewer viewer, string action, DomainError error, CancellationToken cancellationToken)
    {
        await changes.NoteAsync(lines.OnPerson(action, viewer.User), cancellationToken);
        return error;
    }
}
