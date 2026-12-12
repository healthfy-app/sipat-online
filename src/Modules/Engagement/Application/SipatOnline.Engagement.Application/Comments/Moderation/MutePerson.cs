using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>A silenced person reads, and writes neither comments nor in the chat: it is one list for both.</summary>
public sealed class MutePerson(CommentAccess access, ICommentDirectory directory, IMuteList mutes, ICommentStore comments, CommentAudit audit, TimeProvider clock)
    : IUseCase<MutePersonCommand, bool>
{
    private const string MutedReason = "Silenciado a partir de um comentário";

    public async Task<Result<bool>> HandleAsync(MutePersonCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (command.UserId == viewer.User) return Result<bool>.Failure(CommentErrors.MuteSelf);
        if (!await directory.MayModerateAsync(viewer, command.UserId, cancellationToken)) return Result<bool>.Failure(CommentErrors.NoPerson);
        if (!await mutes.SetAsync(viewer.Tenant, command.UserId, command.Muted, viewer.User, MutedReason, clock.GetUtcNow(), cancellationToken)) return Result<bool>.Success(true);
        await audit.WriteAsync(viewer, command.Muted ? "chat.person.muted" : "chat.person.unmuted", "user", command.UserId.ToString("D"), cancellationToken);
        await comments.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
