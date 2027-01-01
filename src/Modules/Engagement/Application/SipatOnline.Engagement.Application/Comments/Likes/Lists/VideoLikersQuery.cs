using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

public sealed record VideoLikersQuery(LikesOf Whose, ListAsked List, int? Days = null);
