using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The administrator switches the comments of the company on or off.</summary>
public sealed class SaveCommentSettings(CommentAccess access, ICommentDirectory directory, AuditedChange changes, AuditLines lines)
    : IUseCase<CommentSettingsCommand, CommentSettings>
{
    public async Task<Result<CommentSettings>> HandleAsync(CommentSettingsCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        if (!viewer.Moderates) return CommentErrors.AdministratorSwitches;
        var enabled = command.Settings.Enabled;
        var kept = await changes.KeepAsync(
            async token => ChangeTrace.When(
                await directory.SwitchAsync(viewer.Tenant, off: !enabled, token),
                lines.OnCompany(enabled ? CommentAuditActions.Enabled : CommentAuditActions.Disabled, viewer.Tenant)),
            cancellationToken);
        return kept.Map(_ => new CommentSettings(enabled));
    }
}
