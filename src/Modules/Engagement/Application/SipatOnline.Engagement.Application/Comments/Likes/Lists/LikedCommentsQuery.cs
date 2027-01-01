using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <param name="OnlyLiked">The ones that got a like in the period, whenever they were written, and not the ones written in it.</param>
public sealed record LikedCommentsQuery(LikesOf Whose, ListAsked List, int? Days = null, bool OnlyLiked = false);
