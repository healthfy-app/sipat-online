namespace SipatOnline.Engagement.Contracts;

/// <summary>Everything a person said and liked, the oldest first.</summary>
/// <param name="ChatNoticeAcceptedAt">When they accepted the notice the chat shows first; null when they never did.</param>
/// <param name="Likes">How many videos they liked, with words or without.</param>
public sealed record PersonWritings(
    DateTimeOffset? ChatNoticeAcceptedAt,
    IReadOnlyList<SaidInChat> InChat,
    IReadOnlyList<SaidOnVideo> OnVideos,
    int Likes,
    IReadOnlyList<SaidOnLike> OnLikes,
    IReadOnlyList<SaidInHelp> InHelp);
