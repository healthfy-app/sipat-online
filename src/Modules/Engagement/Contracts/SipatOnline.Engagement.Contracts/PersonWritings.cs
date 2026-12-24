namespace SipatOnline.Engagement.Contracts;

/// <summary>Everything a person said and liked, the oldest first, and whether they may still write.</summary>
/// <param name="ChatNoticeAcceptedAt">When they accepted the notice the chat shows first; null when they never did.</param>
/// <param name="MutedAt">
/// When they were silenced in the chat and in the comments; null for whoever may write. The reason stays out: it may tell
/// that a colleague reported them.
/// </param>
/// <param name="Likes">How many videos they liked, with words or without.</param>
public sealed record PersonWritings(
    DateTimeOffset? ChatNoticeAcceptedAt,
    DateTimeOffset? MutedAt,
    IReadOnlyList<SaidInChat> InChat,
    IReadOnlyList<SaidOnVideo> OnVideos,
    int Likes,
    IReadOnlyList<SaidOnLike> OnLikes,
    IReadOnlyList<SaidInHelp> InHelp);
