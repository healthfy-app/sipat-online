using SipatOnline.Engagement.Domain.Help;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>How the help names what it shows: the status of a request, the side of a message, a person without a name.</summary>
public static class HelpNames
{
    public const string Unknown = "Colaborador";

    public static string Of(HelpStatus status) => status switch { HelpStatus.Waiting => "waiting", HelpStatus.Answered => "answered", _ => "closed" };

    public static string Of(HelpSide side) => side switch { HelpSide.Requester => "requester", HelpSide.Company => "company", _ => "operation" };
}
