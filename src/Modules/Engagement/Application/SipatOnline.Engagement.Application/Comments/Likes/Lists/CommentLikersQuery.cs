using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

public sealed record CommentLikersQuery(LikesOf Whose, ListAsked List, long CommentId, int? Days = null);
