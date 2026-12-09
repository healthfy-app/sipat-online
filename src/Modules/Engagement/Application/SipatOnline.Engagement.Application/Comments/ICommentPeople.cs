using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Who may write under the videos of a company: the people it silenced, and whether it has comments at all.</summary>
public interface ICommentPeople
{
    Task<Result<IReadOnlyList<CommentMuted>>> MutedAsync(CancellationToken token);

    Task<Result<bool>> MuteAsync(Guid userId, bool muted, CancellationToken token);

    Task<Result<CommentSettings>> SaveSettingsAsync(CommentSettings settings, CancellationToken token);
}
