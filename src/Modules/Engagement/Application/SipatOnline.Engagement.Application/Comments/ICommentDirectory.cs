using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What the comments read of the rest of the platform: the account, the video being watched, the trainings and the company.</summary>
public interface ICommentDirectory
{
    Task<CommentMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken);

    /// <summary>The video the person is watching, when the day is theirs and has opened; null when it is not, or has not.</summary>
    Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken cancellationToken);

    /// <summary>Whether the training is one the person has.</summary>
    Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken cancellationToken);

    /// <summary>When the training ends; null when it is gone.</summary>
    Task<DateTimeOffset?> TrainingEndAsync(Guid trainingId, CancellationToken cancellationToken);

    /// <summary>Switches the comments of the company on or off, whatever its plan says. False when they already were so.</summary>
    Task<bool> SwitchAsync(Guid tenant, bool off, CancellationToken cancellationToken);
}
