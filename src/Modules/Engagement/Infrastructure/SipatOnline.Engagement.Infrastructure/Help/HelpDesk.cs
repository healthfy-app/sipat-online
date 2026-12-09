using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>What the people of the company asked: a page of it, and how many there are of each.</summary>
public sealed record HelpDesk(bool Operation, HelpCounts Counts, IReadOnlyList<HelpRow> Items, bool More);
