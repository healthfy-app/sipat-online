using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Someone who watched a video: how much of it, when they were last at it, and whether they liked it.</summary>
/// <param name="Watched">From 0 to 100; of a video that is in more than one training, the most of it they watched in one.</param>
public sealed record VideoWatcher(Guid PersonId, string? Person, string? Login, Guid CompanyId, string? Company, int Watched, bool Liked, DateTimeOffset LastAt)
{
    public static ColumnOrder<WatcherColumn> Most { get; } = new(WatcherColumn.Watched, true);
}
