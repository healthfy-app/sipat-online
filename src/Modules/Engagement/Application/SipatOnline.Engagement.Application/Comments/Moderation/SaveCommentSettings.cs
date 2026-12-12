using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The administrator switches the comments of the company on or off.</summary>
public sealed class SaveCommentSettings(CommentAccess access, ICommentDirectory directory, ICommentStore comments, CommentAudit audit) : IUseCase<CommentSettingsCommand, CommentSettings>
{
    public async Task<Result<CommentSettings>> HandleAsync(CommentSettingsCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return Result<CommentSettings>.Failure(found.Error);
        var viewer = found.Value;
        if (!viewer.Moderates) return Result<CommentSettings>.Failure(CommentErrors.AdministratorSwitches);
        var enabled = command.Settings.Enabled;
        if (await directory.SwitchedOffAsync(viewer.Tenant, cancellationToken) == enabled)
        {
            await directory.SwitchAsync(viewer.Tenant, off: !enabled, cancellationToken);
            await audit.WriteAsync(viewer, enabled ? "comments.enabled" : "comments.disabled", "tenant", viewer.Tenant.ToString("D"), cancellationToken);
            await comments.SaveAsync(cancellationToken);
        }

        return Result<CommentSettings>.Success(new CommentSettings(enabled));
    }
}
