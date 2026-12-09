using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>What waits for someone of the company: the comments reported and the questions nobody of it answered.</summary>
public sealed record CommentAttention(int Reported, int Questions);
