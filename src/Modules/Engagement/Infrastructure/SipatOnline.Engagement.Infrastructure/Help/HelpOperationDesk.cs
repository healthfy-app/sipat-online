using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>What the companies asked the operation (or what their people asked them): a page of it, and how many there are of each.</summary>
public sealed record HelpOperationDesk(HelpOperationCounts Counts, IReadOnlyList<HelpCompany> Companies, IReadOnlyList<HelpRow> Items, bool More);
