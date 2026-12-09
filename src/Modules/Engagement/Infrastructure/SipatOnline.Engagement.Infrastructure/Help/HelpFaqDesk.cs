using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>Every frequent question, published or not, and what was asked the most in the last <paramref name="Days"/> days.</summary>
public sealed record HelpFaqDesk(IReadOnlyList<HelpArticleRow> Items, IReadOnlyList<HelpDemand> Demand, int Days);
