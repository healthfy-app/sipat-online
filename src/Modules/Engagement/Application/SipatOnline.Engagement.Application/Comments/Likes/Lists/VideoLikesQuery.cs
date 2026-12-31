using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <param name="Days">How far back, in days; null is all the time.</param>
/// <param name="Day">One day only, whatever the period.</param>
/// <param name="Video">One video only, by its reference.</param>
public sealed record VideoLikesQuery(LikesOf Whose, ListAsked List, int? Days = null, DateOnly? Day = null, string? Video = null, bool OnlyWithWords = false);
