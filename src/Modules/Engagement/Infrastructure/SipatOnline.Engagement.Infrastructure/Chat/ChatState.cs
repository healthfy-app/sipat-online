using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// What the chat is for the person asking: whether its groups are on, what they still have to do, and their groups. The
/// help is there in every company, whether the groups are on or not. <paramref name="Audits"/>: reads what was done in the
/// chat of the whole company, which a coordinator does not.
/// </summary>
public sealed record ChatState(bool Available, bool Accepted, bool Muted, bool Moderates, bool Operation, Guid Me, string MyName,
    string? MyPicture, int NoticeVersion, int Reports, IReadOnlyList<ChatGroup> Groups, ChatHelp Help, bool Audits = false);
