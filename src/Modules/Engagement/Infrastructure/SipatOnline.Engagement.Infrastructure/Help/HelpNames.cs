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

/// <summary>How the help names what it shows: the status of a request, the side of a message, a person without a name.</summary>
public static class HelpNames
{
    public const string Unknown = "Colaborador";

    public static string Of(HelpStatus status) => status switch { HelpStatus.Waiting => "waiting", HelpStatus.Answered => "answered", _ => "closed" };

    public static string Of(HelpSide side) => side switch { HelpSide.Requester => "requester", HelpSide.Company => "company", _ => "operation" };
}
