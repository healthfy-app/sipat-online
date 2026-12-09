using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>What the company asked the operation, with the questions that may already answer it.</summary>
public sealed record HelpSupport(bool Operation, IReadOnlyList<HelpArticle> Faq, IReadOnlyList<HelpRow> Items, bool More);
