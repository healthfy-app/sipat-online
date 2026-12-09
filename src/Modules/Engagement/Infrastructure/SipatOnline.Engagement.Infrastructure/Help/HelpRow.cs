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

/// <summary>A request in a list.</summary>
/// <param name="Unread">There is an answer the side that asked has not read.</param>
public sealed record HelpRow(long Id, string Subject, string Status, string Excerpt, string Requester, string? Picture, string? Unit, string? Company,
    Guid CompanyId, bool ToOperation, DateTimeOffset OpenedAt, DateTimeOffset LastMessageAt, DateTimeOffset? WaitingSince, bool Unread);
