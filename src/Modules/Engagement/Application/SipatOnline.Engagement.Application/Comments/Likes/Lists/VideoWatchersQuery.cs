using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

public sealed record VideoWatchersQuery(LikesOf Whose, ListAsked List, string Video);
