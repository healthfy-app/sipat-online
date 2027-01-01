using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>The account of whoever asks, and nothing else of the platform.</summary>
internal sealed class FakeCommentDirectory(CommentMember member) : ICommentDirectory
{
    public Task<CommentMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken) => Task.FromResult<CommentMember?>(member);

    public Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DateTimeOffset?> TrainingEndAsync(Guid trainingId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> SwitchAsync(Guid tenant, bool off, CancellationToken cancellationToken) => throw new NotSupportedException();
}
