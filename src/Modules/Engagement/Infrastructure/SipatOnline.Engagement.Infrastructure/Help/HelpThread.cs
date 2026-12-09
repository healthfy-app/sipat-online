using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>A request with its conversation.</summary>
/// <param name="Asking">Whoever reads is on the side that asked.</param>
/// <param name="CanAnswer">Whoever reads is one of those who answer it.</param>
/// <param name="Company">Only for the operation, which reads every company's.</param>
public sealed record HelpThread(long Id, string Subject, string Status, bool ToOperation, bool Asking, bool CanAnswer, DateTimeOffset OpenedAt,
    DateTimeOffset? WaitingSince, string Requester, string? Picture, string? Unit, string? Sector, string? Company, Guid CompanyId, string? Page, string? Device,
    HelpReference? Origin, HelpReference? Support, Guid? ArticleId, IReadOnlyList<HelpMessage> Messages);
