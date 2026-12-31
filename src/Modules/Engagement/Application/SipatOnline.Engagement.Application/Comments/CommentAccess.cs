using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Who is at the comments, who moderates them, and which comment someone reaches.</summary>
public sealed class CommentAccess(ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, ICommentDirectory directory, ICommentStore comments, CommentWindow window)
{
    public async Task<Result<CommentViewer>> ViewerAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { } tenant || !Guid.TryParse(actor.UserId, out var user))
            return Result<CommentViewer>.Failure(CommentErrors.SignInAgain);
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        // the partner's manager reads the company's comments from outside it, as the operation does
        var reach = await companyReach.CurrentAsync(cancellationToken);
        var outside = operation || reach.ForPartner;
        var member = await directory.MemberAsync(user, tenant.Value, cancellationToken);
        if (member is null || !member.IsActive || (!outside && member.TenantId != tenant.Value)) return Result<CommentViewer>.Failure(CommentErrors.NotMember);
        return Result<CommentViewer>.Success(new CommentViewer(tenant.Value, user, SpeakerNames.Of(member.Name, operation),
            operation ? null : member.Picture, operation, reach.WholeCompany && !reach.ForPartner, !operation && member.Muted, member.Enabled, reach));
    }

    /// <summary>Someone who moderates: the administration, the operation, or a coordinator in their units.</summary>
    public async Task<Result<CommentViewer>> ModeratorAsync(CancellationToken cancellationToken)
    {
        var found = await DeskReaderAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Partner ? Result<CommentViewer>.Failure(CommentErrors.ModeratorsOnly) : found;
    }

    /// <summary>Someone who reads the moderation's desk: who moderates, and the partner's manager, who only reads.</summary>
    public async Task<Result<CommentViewer>> DeskReaderAsync(CancellationToken cancellationToken)
    {
        var found = await ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Reach.Manages ? found : Result<CommentViewer>.Failure(CommentErrors.ModeratorsOnly);
    }

    /// <summary>The operation inside a company, only to look at what its people say (<see cref="CommentViewer.Observing"/>).</summary>
    public async Task<Result<CommentViewer>> ObserverAsync(CancellationToken cancellationToken)
    {
        var found = await ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Operation ? Result<CommentViewer>.Success(found.Value.Observing()) : Result<CommentViewer>.Failure(CommentErrors.OperationOnly);
    }

    /// <summary>A comment this person can see: of a training they have, in sight, and with what it answers in sight too.</summary>
    public async Task<Result<CommentAt>> ReachedAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<CommentAt>.Failure(found.Error);
        var reached = await InSightAsync(found.Value, commentId, cancellationToken);
        return !reached.IsSuccess || await directory.HasTrainingAsync(found.Value, reached.Value.Comment.TrainingId, cancellationToken)
            ? reached : Result<CommentAt>.Failure(CommentErrors.NoComment);
    }

    /// <summary>The same for who only looks: of the company, whoever has the training.</summary>
    public async Task<Result<CommentAt>> ObservedAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await ObserverAsync(cancellationToken);
        return found.IsSuccess ? await InSightAsync(found.Value, commentId, cancellationToken) : Result<CommentAt>.Failure(found.Error);
    }

    /// <summary>The same, to like or report it: the training has not ended.</summary>
    public async Task<Result<CommentAt>> ReachedOpenAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await ReachedAsync(commentId, cancellationToken);
        if (!found.IsSuccess) return found;
        return await window.RefuseAsync(found.Value.Comment.TrainingId, cancellationToken) is { } ended ? Result<CommentAt>.Failure(ended) : found;
    }

    /// <summary>A comment the moderation reaches, or that who moderates wrote.</summary>
    public async Task<Result<CommentAt>> ModeratedAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return Result<CommentAt>.Failure(found.Error);
        return await comments.FindModeratedAsync(found.Value, commentId, ownToo: true, cancellationToken) is { } comment
            ? Result<CommentAt>.Success(new CommentAt(found.Value, comment)) : Result<CommentAt>.Failure(CommentErrors.NoComment);
    }

    private async Task<Result<CommentAt>> InSightAsync(CommentViewer viewer, long commentId, CancellationToken cancellationToken)
    {
        if (!viewer.Enabled) return Result<CommentAt>.Failure(CommentErrors.Unavailable);
        return await comments.FindAsync(commentId, cancellationToken) is { InSight: true } comment &&
            (comment.ParentId is not { } parent || await comments.InSightAsync(parent, cancellationToken))
                ? Result<CommentAt>.Success(new CommentAt(viewer, comment)) : Result<CommentAt>.Failure(CommentErrors.NoComment);
    }
}
