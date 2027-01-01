using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Which likes: the ones of a period or of one of its days, of every video or of one, all of them or only the ones that came with words.</summary>
/// <param name="Day">A day as it is in Brasília; with one, the period does not matter.</param>
public sealed record LikesAsked(VideoLikePeriod Period, DateOnly? Day = null, string? Video = null, bool OnlyWithWords = false);
