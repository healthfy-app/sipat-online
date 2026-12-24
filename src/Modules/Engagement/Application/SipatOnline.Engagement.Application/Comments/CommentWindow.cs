using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>
/// Whether something may still be said or liked in a training: one that ended stays as it was, as for every other thing
/// done in it. Reading it, and taking one's own words back, stay open.
/// </summary>
public sealed class CommentWindow(ICommentDirectory directory, ITrainingWindow window)
{
    /// <summary>Why nothing changes in this training any more, or null.</summary>
    public async Task<DomainError?> RefuseAsync(Guid trainingId, CancellationToken cancellationToken) =>
        await directory.TrainingEndAsync(trainingId, cancellationToken) is { } endsAt ? await window.RefuseFrozenAsync(endsAt, cancellationToken) : null;
}
